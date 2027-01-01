using System.Numerics;

namespace TwinDragons.Simulator;

/// <summary>局面から「どれだけ良い終わり方になりそうか」(0〜1)を見積もる、小さなニューラルネット。</summary>
public sealed class ValueNet
{
    private const int H1 = 64, H2 = 32;
    private static readonly int Inputs = Features.Count;
    // 重みを1本の配列に並べる: 入力→64、64→32、32→1
    private static readonly int O1 = Inputs * H1, O2 = O1 + H1, O3 = O2 + H1 * H2, O4 = O3 + H2, O5 = O4 + H2, Size = O5 + 1;
    private readonly float[] _w = new float[Size];

    public ValueNet(int seed = 1)
    {
        var r = new Random(seed);
        for (var i = 0; i < O1; i++) _w[i] = (float)(r.NextDouble() - 0.5) * 0.3f;
        for (var i = O2; i < O3; i++) _w[i] = (float)(r.NextDouble() - 0.5) * 0.35f;
        for (var i = O4; i < O5; i++) _w[i] = (float)(r.NextDouble() - 0.5) * 0.35f;
    }

    /// <summary>計算用の作業場所。スレッドごとに1つ使う。</summary>
    public sealed class Scratch
    {
        public readonly Features.Buffer Input = new();
        internal readonly float[] A1 = new float[H1], A2 = new float[H2], G1 = new float[H1];
    }

    public float Eval(Scratch s) => Forward(s, s.Input.Index.AsSpan(0, s.Input.N), s.Input.Value);

    private float Forward(Scratch s, ReadOnlySpan<int> index, ReadOnlySpan<float> value)
    {
        var a1 = s.A1;
        Array.Copy(_w, O1, a1, 0, H1);
        for (var k = 0; k < index.Length; k++) AddScaled(a1, 0, _w, index[k] * H1, value[k], H1);
        for (var i = 0; i < H1; i++) if (a1[i] < 0) a1[i] *= 0.01f;
        var sum = _w[O5];
        for (var j = 0; j < H2; j++)
        {
            var v = _w[O3 + j] + Dot(_w, O2 + j * H1, a1, H1);
            s.A2[j] = v = v < 0 ? v * 0.01f : v;
            sum += v * _w[O4 + j];
        }
        return 1f / (1f + MathF.Exp(-sum));
    }

    private static void AddScaled(float[] to, int at, float[] from, int start, float scale, int n)
    {
        var s = new Vector<float>(scale);
        for (var i = 0; i < n; i += Vector<float>.Count)
            (new Vector<float>(to, at + i) + s * new Vector<float>(from, start + i)).CopyTo(to, at + i);
    }

    private static float Dot(float[] a, int start, float[] b, int n)
    {
        var sum = Vector<float>.Zero;
        for (var i = 0; i < n; i += Vector<float>.Count) sum += new Vector<float>(a, start + i) * new Vector<float>(b, i);
        return Vector.Sum(sum);
    }

    public readonly record struct Sample(int[] Index, float[] Value, float Target);

    /// <summary>実際の結果に近づくように重みを直す(Adam)。</summary>
    /// <returns>最後の周の平均二乗誤差。</returns>
    public double Train(Sample[] data, int epochs, float rate, int seed)
    {
        const int Batch = 256;
        const float B1 = 0.9f, B2 = 0.999f;
        float[] grad = new float[Size], m = new float[Size], v = new float[Size];
        var parts = Enumerable.Range(0, Math.Min(4, Environment.ProcessorCount)).Select(_ => (S: new Scratch(), G: new float[Size])).ToArray();
        var random = new Random(seed);
        double error = 0;
        var step = 0;
        var total = epochs * (data.Length / Batch);
        for (var e = 0; e < epochs; e++)
        {
            random.Shuffle(data);
            error = 0;
            for (var start = 0; start + Batch <= data.Length; start += Batch)
            {
                var errors = new double[parts.Length];
                Parallel.For(0, parts.Length, p =>
                {
                    var (s, g) = parts[p];
                    Array.Clear(g);
                    for (var i = start + p; i < start + Batch; i += parts.Length) errors[p] += Backward(s, data[i], g);
                });
                error += errors.Sum();
                Array.Clear(grad);
                foreach (var (_, g) in parts) AddScaled(grad, 0, g, 0, 1f / Batch, Size - Size % Vector<float>.Count);
                for (var i = Size - Size % Vector<float>.Count; i < Size; i++) grad[i] = parts.Sum(p => p.G[i]) / Batch;
                step++;
                var lr = rate * (1f - 0.9f * step / total) * MathF.Sqrt(1 - MathF.Pow(B2, step)) / (1 - MathF.Pow(B1, step));
                for (var i = 0; i < Size; i++)
                {
                    m[i] = B1 * m[i] + (1 - B1) * grad[i];
                    v[i] = B2 * v[i] + (1 - B2) * grad[i] * grad[i];
                    _w[i] -= lr * m[i] / (MathF.Sqrt(v[i]) + 1e-8f);
                }
            }
            error /= data.Length;
        }
        return error;
    }

    private double Backward(Scratch s, in Sample d, float[] g)
    {
        var y = Forward(s, d.Index, d.Value);
        var top = y - d.Target; // 交差エントロピーの傾き
        var g1 = s.G1;
        Array.Clear(g1);
        g[O5] += top;
        for (var j = 0; j < H2; j++)
        {
            g[O4 + j] += top * s.A2[j];
            var d2 = top * _w[O4 + j] * (s.A2[j] < 0 ? 0.01f : 1f);
            g[O3 + j] += d2;
            AddScaled(g, O2 + j * H1, s.A1, 0, d2, H1);
            AddScaled(g1, 0, _w, O2 + j * H1, d2, H1);
        }
        for (var i = 0; i < H1; i++)
        {
            if (s.A1[i] < 0) g1[i] *= 0.01f;
            g[O1 + i] += g1[i];
        }
        for (var k = 0; k < d.Index.Length; k++) AddScaled(g, d.Index[k] * H1, g1, 0, d.Value[k], H1);
        return top * top;
    }

    public ValueNet Copy()
    {
        var n = new ValueNet();
        Array.Copy(_w, n._w, Size);
        return n;
    }

    public void Save(string path)
    {
        var bytes = new byte[Size * 2];
        for (var i = 0; i < Size; i++) BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (Half)_w[i]);
        File.WriteAllBytes(path, bytes);
    }

    /// <returns>カードの種類が変わって大きさが合わない時はnull。</returns>
    public static ValueNet? Load(string path)
    {
        if (!File.Exists(path)) return null;
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != Size * 2) return null;
        var n = new ValueNet();
        for (var i = 0; i < Size; i++) n._w[i] = (float)BitConverter.ToHalf(bytes, i * 2);
        return n;
    }
}

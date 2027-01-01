using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>
/// 自分のターンを終え、敵の攻撃を受けた直後(次の手札を引く前)の局面を、数の並びに直す。
/// 引く順番のような、人間に見えない情報は入れない。
/// </summary>
public static class Features
{
    private static readonly Dictionary<CardSpec, int> CardIndex =
        CardSet.Current.All.Select((c, i) => (c, i)).ToDictionary(x => x.c, x => x.i, ReferenceEqualityComparer.Instance as IEqualityComparer<CardSpec>);
    private static readonly PowerSpec[] Powers =
        CardSet.Current.Powers;

    private static readonly int Cards = CardSet.Current.All.Count;
    private const int EnemyLook = 4, Scalars = 31 + 2 * EnemyLook;
    public static readonly int Count = 4 * Cards + 2 * Powers.Length + Scalars;

    /// <summary>0でない所だけを並べたもの。</summary>
    public sealed class Buffer
    {
        public int N;
        public readonly int[] Index = new int[Count];
        public readonly float[] Value = new float[Count];
        internal readonly float[] Dense = new float[4 * Cards];

        internal void Add(int i, float v)
        {
            if (v == 0) return;
            Index[N] = i;
            Value[N++] = v;
        }
    }

    public static void Extract(Battle b, Buffer f)
    {
        f.N = 0;
        var dense = f.Dense;
        Array.Clear(dense);
        int growth = 0, discount = 0;
        void Count(List<SimCard> cards, int group)
        {
            foreach (var c in cards)
            {
                var i = CardIndex[c.Spec];
                dense[group * Cards + i] += 0.5f;
                if (group != 0) dense[i] += 0.5f; // 0番の組は、残っている全部の枚数
                if (c.Upgraded) dense[3 * Cards + i] += 0.5f;
                growth += c.Growth;
                discount += c.Discount;
            }
        }
        Count(b.Draw, 1);
        Count(b.Hand, 2);
        foreach (var c in b.Discard)
        {
            var i = CardIndex[c.Spec];
            dense[i] += 0.5f;
            if (c.Upgraded) dense[3 * Cards + i] += 0.5f;
            growth += c.Growth;
            discount += c.Discount;
        }
        for (var i = 0; i < dense.Length; i++) f.Add(i, dense[i]);

        var at = dense.Length;
        foreach (var p in b.Powers)
        {
            var i = Array.IndexOf(Powers, p.Spec);
            f.Add(at + i, p.Amount / 5f);
            f.Add(at + Powers.Length + i, p.Counter / 10f);
        }
        at += 2 * Powers.Length;

        var enemyHp = Math.Max(0, b.EnemyHp);
        int size = b.Draw.Count + b.Discard.Count + b.Hand.Count, coming = 0;
        void Scalar(float v) => f.Add(at++, v);
        Scalar(b.Hp / 74f);
        Scalar(b.Hp < 10 ? 1 : 0);
        Scalar(b.Hp < 25 ? 1 : 0);
        Scalar(b.Hp < 45 ? 1 : 0);
        Scalar(enemyHp / 100f);
        Scalar(enemyHp < 20 ? 1 : 0);
        Scalar(enemyHp < 45 ? 1 : 0);
        Scalar(enemyHp < 90 ? 1 : 0);
        Scalar(MathF.Sqrt(enemyHp) / 14f);
        // 兄妹の版に気はないので、場所を借りて破滅と、倒すまでの残りを入れる。下の2か所も、自分の破滅と、倒れるまでの残りに使う
        var left = Math.Max(0, enemyHp - b.EnemyDoom);
        Scalar(b.HasFront ? b.EnemyDoom / 50f : b.Red / 6f);
        Scalar(b.HasFront ? left / 100f : b.Blue / 6f);
        Scalar(b.HasFront ? MathF.Sqrt(left) / 14f : Math.Min(b.Red, b.Blue) / 6f);
        Scalar(b.Cross.Total / 10f);
        Scalar(b.HasFront ? b.OwnDoom / 20f : b.Cross.Purples / 10f);
        Scalar(b.EnemyVulnerable / 2f);
        Scalar(b.EnemyWeak / 2f);
        Scalar(growth / 10f);
        Scalar(b.HasFront ? (b.Hp - b.OwnDoom) / 74f : discount / 3f);
        Scalar(size / 20f);
        Scalar(b.Draw.Count / 10f);
        Scalar(b.Draw.Count < 5 ? 1 : 0);
        Scalar(b.Turn / 10f);
        for (var i = 0; i < EnemyLook; i++)
        {
            var (damage, hits) = b.Enemy.On(b.Turn + i);
            coming += damage * hits;
            Scalar(damage * hits / 20f);
            Scalar(hits > 1 ? 1 : 0);
        }
        Scalar(coming / 60f);
        Scalar(coming >= b.Hp ? 1 : 0);
        for (var k = Kata.Fist; k <= Kata.Step; k++) Scalar(b.HasFront ? k switch
            {
                Kata.Fist => b.Charge / 4f,
                Kata.Palm => (b.Energy - Battle.EnergyPerTurn) / 3f,
                Kata.Kick => b.PendingDraws / 3f,
                _ => b.Block / 20f,
            } : b.KeepsStance && b.LastKata == k ? 1 : 0); // 兄妹の版に型はないので、場所を借りる
        Scalar(b.KeepsStance && b.Cross.LastColor == DragonType.Red ? 1 : 0);
        Scalar(b.KeepsStance && b.Cross.LastColor == DragonType.Blue ? 1 : 0);
        Scalar(1);
    }
}

using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>
/// 強い自動プレイ。1ターンの使い方をすべて調べ、終わった局面の良さを <see cref="ValueNet"/> で比べる。
/// 引く順番は見ない。引く効果と次のターンは、山札の並びを何通りか想像して平均を取る。
/// </summary>
public sealed class Brain(ValueNet net)
{
    /// <summary>引く効果のある使い方を、いくつまで、何通りの並びで試すか。</summary>
    public int DrawLines { get; init; } = 3;
    public int DrawSamples { get; init; } = 4;
    /// <summary>次のターンまで読む候補の数と、1候補ごとの並びの数。0なら読まない。</summary>
    public int NextTurnLines { get; init; }
    public int NextTurnSamples { get; init; } = 8;

    private readonly ValueNet.Scratch _scratch = new();
    private readonly record struct Candidate(int[] Line, double Value, Battle State);

    /// <summary>勝てば残りHPが多いほど高く、負ければ0。</summary>
    public static float Outcome(bool won, int hp) => won ? 0.4f + 0.6f * Math.Clamp(hp / 74f, 0, 1) : 0;

    /// <param name="onLeaf">ターンを終えるたびに、その局面を受け取る。学習に使う。</param>
    public (bool Won, int Turns, int HpLeft) Run(Battle b, int seed = 0, Action<Battle>? onLeaf = null, double explore = 0, int maxTurns = 40)
    {
        var random = new Random(seed);
        while (b.Turn <= maxTurns)
        {
            while (!b.Won && !b.Lost)
            {
                var line = Decide(b, random, explore);
                var drawn = b.CardsDrawnByEffects;
                foreach (var i in line) b.Play(i);
                if (line.Length == 0 || b.CardsDrawnByEffects == drawn) break;
            }
            if (b.Won) return (true, b.Turn, b.Hp);
            if (b.Lost) break;
            if (onLeaf != null && Leaf(b) is { Lost: false } leaf) onLeaf(leaf);
            b.EndTurn();
            if (b.Lost) break;
        }
        return (false, b.Turn, Math.Max(0, b.Hp));
    }

    public (bool Won, int Turns, int HpLeft) Fight(Battle b) => Run(b);

    /// <summary>次に使うカードの並び。引く効果のカードまでで区切る。空ならターンを終える。</summary>
    public int[] Decide(Battle real, Random random, double explore = 0)
    {
        var root = real.Clone();
        root.HidesDraws = true;
        root.CardsDrawnByEffects = 0;
        var all = Search(root);
        if (explore > 0 && random.NextDouble() < explore) return all[random.Next(all.Count)].Line;

        var top = all.Where(c => c.State.CardsDrawnByEffects == 0).OrderByDescending(c => c.Value)
            .Take(Math.Max(1, NextTurnLines)).ToList();
        if (top[0].State.Won) return top[0].Line;

        var draws = all.Where(c => c.State.CardsDrawnByEffects > 0).OrderByDescending(c => c.Value).Take(DrawLines).ToList();
        if (top.Count + draws.Count == 1) return top[0].Line;
        // どの候補も同じ並びを使い、運の差で選ばないようにする
        var seeds = Enumerable.Range(0, Math.Max(DrawSamples, NextTurnSamples)).Select(_ => random.Next()).ToArray();

        var best = top[0];
        if (NextTurnLines > 0)
        {
            foreach (var c in top) Consider(c with { Value = seeds.Take(NextTurnSamples).Average(s => NextTurn(c.State, s)) }, c.Equals(top[0]));
        }
        foreach (var c in draws)
        {
            var value = seeds.Take(DrawSamples).Average(s =>
            {
                var b = real.Imagine(s);
                b.CardsDrawnByEffects = 0;
                foreach (var i in c.Line) b.Play(i);
                if (b.Won || b.Lost) return Value(b);
                b.HidesDraws = true;
                b.CardsDrawnByEffects = 0;
                var after = Search(b).MaxBy(x => x.Value);
                return NextTurnLines > 0 && !after.State.Won ? NextTurn(after.State, s) : after.Value;
            });
            Consider(c with { Value = value }, false);
        }
        return best.Line;

        void Consider(Candidate c, bool first)
        {
            if (first || c.Value > best.Value) best = c;
        }
    }

    private double NextTurn(Battle end, int seed)
    {
        if (end.Won || end.Lost) return Value(end);
        var b = end.Imagine(seed);
        b.EndTurn();
        if (b.Lost) return 0;
        b.HidesDraws = true;
        b.CardsDrawnByEffects = 0;
        return Search(b).Max(c => c.Value);
    }

    /// <summary>引く効果が出るまでの使い方をすべて調べる。</summary>
    private List<Candidate> Search(Battle root)
    {
        List<Candidate> found = [new([], Value(root), root)];
        List<int> line = [];
        HashSet<ulong> seen = [];
        Visit(root);
        return found;

        void Visit(Battle b)
        {
            for (var i = 0; i < b.Hand.Count; i++)
            {
                var card = b.Hand[i];
                if (!b.CanPlay(card)) continue;
                var repeated = false;
                for (var j = 0; j < i && !repeated; j++) repeated = b.Hand[j].Equals(card);
                if (repeated) continue;
                var next = b.Clone();
                next.Play(i);
                if (!seen.Add(Key(next))) continue;
                line.Add(i);
                found.Add(new([.. line], Value(next), next));
                if (!next.Won && !next.Lost && next.CardsDrawnByEffects == 0) Visit(next);
                line.RemoveAt(line.Count - 1);
            }
        }
    }

    private double Value(Battle b)
    {
        if (b.Won) return Outcome(true, b.Hp) + 0.001 * b.Energy;
        if (b.Lost) return 0;
        var end = Leaf(b);
        if (end.Won) return Outcome(true, end.Hp);
        if (end.Lost) return -0.0001 * end.EnemyHp;
        Features.Extract(end, _scratch.Input);
        // 引いたのに見ていないカードは、エナジーが残っているほど役に立つ
        return net.Eval(_scratch) + (b.CardsDrawnByEffects == 0 ? 0 : 0.01 * b.CardsDrawnByEffects * Math.Min(b.Energy, 2));
    }

    private static Battle Leaf(Battle b)
    {
        var end = b.Clone();
        end.HidesDraws = true;
        end.EndTurn();
        return end;
    }

    /// <summary>戦闘が始まる前の、デッキの見積もり。</summary>
    public double Foresee(EnemyPlan enemy, IEnumerable<SimCard> deck, int hp)
    {
        Features.Extract(CardSet.Current.NewBattle(enemy, deck, hp, 0, hidesDraws: true), _scratch.Input);
        return net.Eval(_scratch);
    }

    private static ulong Key(Battle b)
    {
        ulong hand = 0;
        foreach (var c in b.Hand) hand += Mix((ulong)(uint)c.GetHashCode());
        var h = Mix(hand);
        void Add(int v) => h = Mix(h ^ (uint)v);
        Add(b.Hp);
        Add(b.EnemyHp);
        Add(b.EnemyDoom | b.OwnDoom << 16);
        Add(b.Block);
        Add(b.Energy | b.Red << 8 | b.Blue << 16 | b.AttacksThisTurn << 24);
        Add(b.EnemyVulnerable | b.EnemyWeak << 8 | b.CardsDrawnByEffects << 16);
        Add(b.KataUsed);
        Add((int?)b.LastKata ?? -1);
        Add(b.Charge);
        Add(b.Cross.GetState());
        foreach (var p in b.Powers) Add(HashCode.Combine(p.Spec.Name, p.Amount, p.Counter));
        return h;
    }

    private static ulong Mix(ulong z)
    {
        z += 0x9E3779B97F4A7C15;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return z ^ (z >> 31);
    }
}

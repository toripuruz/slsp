using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>
/// 自動プレイ。手番ごとに使い方の順番をすべて試し、一番良い終わり方を選ぶ。
/// 先のターンの引きは読まないので、人間より少し下手。
/// </summary>
public static class AutoPlayer
{
    public static (bool Won, int Turns, int HpLeft) Run(Battle b, int maxTurns = 40)
    {
        while (b.Turn <= maxTurns)
        {
            foreach (var index in BestLine(b)) b.Play(index);
            if (b.Won) return (true, b.Turn, b.Hp);
            b.EndTurn();
            if (b.Lost) break;
        }
        return (false, b.Turn, Math.Max(0, b.Hp));
    }

    private static List<int> BestLine(Battle start)
    {
        var best = Score(start);
        List<int> bestLine = [], line = [];
        var seen = new HashSet<string>();
        Visit(start);
        return bestLine;

        void Visit(Battle b)
        {
            var tried = new HashSet<SimCard>();
            for (var i = 0; i < b.Hand.Count; i++)
            {
                if (!b.CanPlay(b.Hand[i]) || !tried.Add(b.Hand[i])) continue;
                var next = b.CloneForSearch();
                next.Play(i);
                if (!seen.Add(Key(next))) continue;
                line.Add(i);
                var score = Score(next);
                if (score > best) (best, bestLine) = (score, [.. line]);
                if (!next.Won) Visit(next);
                line.RemoveAt(line.Count - 1);
            }
        }
    }

    private static string Key(Battle b) =>
        string.Join(',', b.Hand.Select(c => $"{c.Spec.Name}{c.Upgraded}{c.Growth}").Order())
        + $"|{b.EnemyHp}|{b.Block}|{b.Energy}|{b.Red}|{b.Blue}|{b.Cross.CountOn(b.Turn)}|{LastColor(b)}";

    // 交差は「次に何色を使うと成立するか」だけが先の結果に影響する
    private static bool LastColor(Battle b) => b.Cross.Clone().Record(b.Turn, DragonType.Red);

    private static double Score(Battle b)
    {
        if (b.Won) return 1_000_000 + b.Hp;
        var lost = Math.Max(0, b.IncomingDamage - b.Block);
        if (lost >= b.Hp) return -1_000_000 - b.EnemyHp;
        var kept = b.Hand.Where(c => c.Spec.Vars.ContainsKey(V.RetainGrowth)).Sum(c => 0.5 * c.Var(V.RetainGrowth));
        return -b.EnemyHp - 1.2 * lost + 1.0 * (b.Red + b.Blue) + kept;
    }
}

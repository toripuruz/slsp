using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>
/// 計算式だけの自動プレイ。手番ごとに使い方の順番をすべて試し、一番良い終わり方を選ぶ。
/// <see cref="Brain"/> が学び始める時の手本と、強さを比べる相手に使う。
/// </summary>
public static class AutoPlayer
{
    /// <summary>自動プレイの癖。Powerはパワーをどれだけ優先するか、Damageは守りに比べて攻撃をどれだけ優先するか。</summary>
    public sealed record Taste(double Power, double Damage);

    /// <summary>手本が偏らないように、いくつかの癖を使い分ける。</summary>
    public static readonly Taste[] Tastes = [new(0.25, 1), new(0.5, 1), new(1, 1), new(0.25, 0.6), new(0.5, 0.6), new(0.5, 1.5)];

    public static (bool Won, int Turns, int HpLeft) Run(Battle b, Taste? taste = null, int maxTurns = 40, Action<Battle>? onLeaf = null)
    {
        while (b.Turn <= maxTurns)
        {
            PlayTurn(b, taste ?? Tastes[1]);
            if (b.Won) return (true, b.Turn, b.Hp);
            if (onLeaf != null)
            {
                var end = b.Clone();
                end.HidesDraws = true;
                end.EndTurn();
                if (!end.Lost) onLeaf(end);
            }
            b.EndTurn();
            if (b.Lost) break;
        }
        return (false, b.Turn, Math.Max(0, b.Hp));
    }

    /// <summary>引く効果があったら、新しい手札を見て考え直す。</summary>
    private static void PlayTurn(Battle b, Taste taste)
    {
        while (!b.Won && !b.Lost)
        {
            var line = BestLine(b, taste);
            if (line.Count == 0) return;
            foreach (var index in line)
            {
                var drawn = b.CardsDrawnByEffects;
                b.Play(index);
                if (b.Won || b.Lost || b.CardsDrawnByEffects > drawn) break;
            }
        }
    }

    private static List<int> BestLine(Battle real, Taste taste)
    {
        var start = real.Clone();
        start.HidesDraws = true;
        start.CardsDrawnByEffects = 0;
        var best = Score(start, taste);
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
                var next = b.Clone();
                next.Play(i);
                if (!seen.Add(Key(next))) continue;
                line.Add(i);
                var score = Score(next, taste);
                if (score > best) (best, bestLine) = (score, [.. line]);
                if (!next.Won && !next.Lost) Visit(next);
                line.RemoveAt(line.Count - 1);
            }
        }
    }

    private static string Key(Battle b) =>
        string.Join(',', b.Hand.Select(c => $"{c.Spec.Name}{c.Upgraded}{c.Growth}{c.Discount}").Order())
        + $"|{b.Hp}|{b.AttacksThisTurn}|{b.KataUsed}|{b.LastKata}|{b.Charge}|{b.CardsDrawnByEffects}|{string.Join(',', b.Powers.Select(p => $"{p.Spec.Name}{p.Amount}{p.Counter}"))}|{b.EnemyHp}|{b.EnemyDoom}|{b.OwnDoom}|{b.EnemyVulnerable}|{b.EnemyWeak}|{b.Block}|{b.Energy}|{b.Red}|{b.Blue}|{b.Cross.CountOn(b.Turn)}|{b.Cross.Total}|{LastColor(b)}";

    // 交差は「次に何色を使うと成立するか」だけが先の結果に影響する
    private static bool LastColor(Battle b) => b.Cross.Clone().Record(b.Turn, DragonType.Red);

    private static double Score(Battle b, Taste taste)
    {
        if (b.Won) return 1_000_000 + b.Hp;
        if (b.Lost) return -2_000_000;
        if (b.IsDoomed) return -1_500_000;
        // ターン終了時に働くパワー(山の構え)の分も見込む
        var stance = b.AttacksThisTurn == 0 ? AmountOf(b, Balance.MountainStance.Power!) : 0;
        var lost = Math.Max(0, b.IncomingDamage - b.Block - stance);
        if (lost >= b.Hp) return -1_000_000 - b.EnemyHp;

        var held = b.Hand.Sum(c => c.Spec.Vars.ContainsKey(V.RetainGrowth) ? 0.5 * c.Var(V.RetainGrowth)
            : c.Spec.Vars.ContainsKey(V.RetainDiscount) ? 8 : c.Spec.Retain ? 3 : 0);
        // 引いたカードは、エナジーが残っているほど役に立つ
        var draws = b.CardsDrawnByEffects * (b.Energy > 0 ? 4.0 : 1.5);
        var turnsLeft = Math.Clamp(b.EnemyHp / 18.0, 0.5, 6);
        var powers = b.Powers.Sum(p => p.Amount * PowerValue(p.Spec)) * turnsLeft * taste.Power * taste.Damage;
        if (b.HasFront)
            draws += AmountOf(b, DuoCards.Vigor) + 0.7 * (1 + b.Charge) * (b.Front == DragonType.Blue ? 1.5 * AmountOf(b, DuoCards.BrotherGuard) : AmountOf(b, DuoCards.SisterBlow));
        return -taste.Damage * (b.EnemyHp - 0.7 * b.EnemyDoom) + 1.2 * (b.Hp - lost) - 0.5 * b.OwnDoom + 1.0 * (b.Red + b.Blue) + 1.1 * (AmountOf(b, Balance.CoiledForce) + stance) + held + draws + powers
            // 次のターン以降にも残る弱体と脱力
            + 6 * Math.Max(0, b.EnemyVulnerable - 1) + 4 * Math.Max(0, b.EnemyWeak - 1);
    }

    private static int AmountOf(Battle b, PowerSpec power) =>
        b.Powers.FirstOrDefault(p => p.Spec == power)?.Amount ?? 0;

    /// <summary>パワー1あたり、1ターンにダメージ何点分の働きをするかの見積もり。</summary>
    private static readonly Dictionary<PowerSpec, double> PowerValues = new()
    {
        [Balance.CoiledForce] = 0, // 1ターンごとではなく、下で1回分として数える
        [Balance.MountainStance.Power!] = 0.3,
        [Balance.OneBlowCreed.Power!] = 0.9,
        [Balance.Unyielding.Power!] = 0.8,
        [Balance.FlowingForm.Power!] = 4,
        [Balance.BlueMastery.Power!] = 3.5,
        [Balance.EndlessCombo.Power!] = 0.45,
        [Balance.Resonance.Power!] = 5,
        [Balance.RisingViolet] = 2.5,
        [Balance.VioletBreath.Power!] = 0.8,
        [Balance.CrimsonAzureFlow.Power!] = 4,
        [Balance.IronShirt.Power!] = 1,
        [Balance.AUn.Power!] = 6,
        [DuoCards.BrotherGuard] = 1,
        [DuoCards.Vigor] = 0, // 1回だけなので、上で別に数える
        [DuoCards.Unison.Power!] = 5,
        [DuoCards.ThousandArts.Power!] = 4,
        [DuoCards.Resonance.Power!] = 2,
        [DuoCards.SingleMind.Power!] = 2,
    };

    private static double PowerValue(PowerSpec power) => PowerValues.GetValueOrDefault(power, 1);
}

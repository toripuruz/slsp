using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>試すための敵とデッキ。敵は本編のデータではなく、強さの目安として作ったもの。</summary>
public static class Scenarios
{
    public static readonly EnemyPlan Mob = new("雑魚", 48, [(7, 1), (11, 1), (5, 2)]);
    public static readonly EnemyPlan Elite = new("エリート", 95, [(9, 1), (15, 1), (6, 3)], Ramp: 2);
    public static readonly EnemyPlan Boss = new("ボス", 190, [(12, 1), (0, 0), (18, 1), (5, 4)], Ramp: 3);
    public static readonly EnemyPlan[] Enemies = [Mob, Elite, Boss];

    /// <summary>初期デッキに、その軸のカードを8枚足したもの。中盤のデッキの目安。</summary>
    public static readonly (string Name, CardSpec[] Added)[] Decks =
    [
        ("初期", []),
        ("赤龍", [Balance.CoiledPunch, Balance.IronStance, Balance.BattleCry, Balance.PiercingForce,
            Balance.ChargeUp, Balance.OneBlowCreed, Balance.RedDragonSkybreaker, Balance.BackToBack]),
        ("青龍", [Balance.SwallowTriple, Balance.FlowingParry, Balance.DoublePalm, Balance.CalmMind,
            Balance.BlueMastery, Balance.FlowingForm, Balance.BlueDragonFlurry, Balance.BackToBack]),
        ("紫龍", [Balance.CrimsonAzureCombo, Balance.InStride, Balance.SpiralThrust, Balance.VioletBreath,
            Balance.CrimsonAzureCombo, Balance.IronStance, Balance.FlowingParry, Balance.BackToBack]),
    ];
}

/// <summary>コピーできる乱数。先読みや「一手戻す」で、元の戦闘に影響を与えないために使う。</summary>
public sealed class SimRandom(ulong state)
{
    private ulong _s = state;

    public int Next(int max)
    {
        var z = _s += 0x9E3779B97F4A7C15;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return (int)((z ^ (z >> 31)) % (ulong)max);
    }

    public List<T> Shuffled<T>(IEnumerable<T> items)
    {
        List<T> a = [.. items];
        for (var i = a.Count - 1; i > 0; i--)
        {
            var j = Next(i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
        return a;
    }

    public SimRandom Clone() => new(_s);
}

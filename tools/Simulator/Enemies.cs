using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>試すための敵とデッキ。敵は本編の1層を目安に作ったもので、固有の能力は入れていない。</summary>
public static class Scenarios
{
    public static readonly EnemyPlan Mob = new("雑魚", 48, [(7, 1), (11, 1), (5, 2)]);
    /// <summary>本編のByrdonis(HP81〜84、16の一撃か3×3、毎ターン筋力+1)が目安。実際の戦闘は平均4〜5ターン。</summary>
    public static readonly EnemyPlan Elite = new("エリート", 90, [(16, 1), (3, 3)], Ramp: 2);
    /// <summary>本編のVantomの攻撃の順番。HPは173だが、最初の8回を1ダメージに抑える能力の分を足した。実際の戦闘は平均8.4ターン。</summary>
    public static readonly EnemyPlan Boss = new("ボス", 190, [(7, 1), (6, 2), (26, 1), (0, 0)], Ramp: 2);
    public static readonly EnemyPlan[] Enemies = [Mob, Elite, Boss];

    /// <summary>連戦の順番。</summary>
    public static readonly EnemyPlan[] Run =
    [
        Mob,
        Mob with { Hp = 58, Attacks = [(5, 2), (12, 1), (0, 0)] },
        Elite,
        Mob with { Hp = 72, Attacks = [(4, 3), (13, 1), (9, 1)], Ramp = 1 },
        Boss,
    ];

    /// <summary>AIの練習相手。強い敵を多めにする。</summary>
    public static readonly EnemyPlan[] TrainingEnemies = [.. Run, Elite, Boss, Boss];

    /// <summary>初期デッキに、その軸のカードを8枚足したもの。中盤のデッキの目安。</summary>
    public static readonly (string Name, CardSpec[] Added)[] Decks =
    [
        ("初期", []),
        ("赤龍", [Balance.CoiledPunch, Balance.IronStance, Balance.BattleCry, Balance.PiercingForce,
            Balance.ChargeUp, Balance.OneBlowCreed, Balance.RedDragonSkybreaker, Balance.BackToBack]),
        ("青龍", [Balance.SwallowTriple, Balance.FlowingParry, Balance.DoublePalm, Balance.CalmMind,
            Balance.BlueMastery, Balance.FlowingForm, Balance.BlueDragonFlurry, Balance.BackToBack]),
        ("紫龍", [Balance.CrimsonAzureCombo, Balance.InStride, Balance.YinYangPalm, Balance.Resonance,
            Balance.VioletBreath, Balance.IronStance, Balance.FlowingParry, Balance.BackToBack]),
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

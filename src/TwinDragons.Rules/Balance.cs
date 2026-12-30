using static TwinDragons.Rules.DragonType;
using static TwinDragons.Rules.SpecKind;
using static TwinDragons.Rules.SpecRarity;

namespace TwinDragons.Rules;

/// <summary>
/// 双龍の数値と効果の一覧。バランス調整はこのファイルだけを直す。
/// new(12, 15) は「通常12、強化後15」。
/// </summary>
public static class Balance
{
    public const int KiCap = 6;
    public const int StartingHp = 74;
    public const int StartingGold = 99;
    public const int PendantKi = 1; // 対の龍佩
    public const int PearlKi = 2;   // 双龍の宝珠

    // ---- 初期デッキ ----

    public static readonly CardSpec Strike = new("StrikeTwinDragons", Red, Attack, Basic, 1,
        new Dictionary<string, Num> { [V.Damage] = new(6, 9) },
        c => c.Attack(c[V.Damage]));

    public static readonly CardSpec Defend = new("DefendTwinDragons", Blue, Skill, Basic, 1,
        new Dictionary<string, Num> { [V.Block] = new(5, 8) },
        c => c.GainBlock(c[V.Block]));

    /// <summary>崩拳</summary>
    public static readonly CardSpec CrushingFist = new("CrushingFist", Red, Attack, Basic, 2,
        new Dictionary<string, Num> { [V.Damage] = new(12, 15), [V.Hakkei] = 2, [V.Bonus] = new(6, 8) },
        async c =>
        {
            var bonus = await c.TrySpendKi(KiColor.Red, c[V.Hakkei]) ? c[V.Bonus] : 0;
            await c.Attack(c[V.Damage] + bonus);
        })
    { IsPrimed = s => s.Ki(KiColor.Red) >= s[V.Hakkei] };

    /// <summary>流水連打</summary>
    public static readonly CardSpec FlowingStrikes = new("FlowingStrikes", Blue, Attack, Basic, 1,
        new Dictionary<string, Num> { [V.Damage] = new(3, 4), [V.Hits] = 2, [V.Hakkei] = 2, [V.Bonus] = 2 },
        async c =>
        {
            var bonus = await c.TrySpendKi(KiColor.Blue, c[V.Hakkei]) ? c[V.Bonus] : 0;
            await c.Attack(c[V.Damage], c[V.Hits] + bonus);
        })
    { IsPrimed = s => s.Ki(KiColor.Blue) >= s[V.Hakkei] };

    // ---- 赤龍 ----

    /// <summary>力溜め突き</summary>
    public static readonly CardSpec CoiledPunch = new("CoiledPunch", Red, Attack, Common, 2,
        new Dictionary<string, Num> { [V.Damage] = new(12, 15), [V.RetainGrowth] = new(5, 7) },
        c => c.Attack(c[V.Damage]))
    { Retain = true };

    /// <summary>剛気の構え</summary>
    public static readonly CardSpec IronStance = new("IronStance", Red, Skill, Common, 1,
        new Dictionary<string, Num> { [V.Block] = new(7, 10), [V.RedKi] = 1 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.GainKi(KiColor.Red, c[V.RedKi]);
        });

    /// <summary>赤龍・崩天</summary>
    public static readonly CardSpec RedDragonSkybreaker = new("RedDragonSkybreaker", Red, Attack, Uncommon, 3,
        new Dictionary<string, Num> { [V.Damage] = new(20, 26), [V.PerKi] = new(5, 6) },
        async c =>
        {
            var spent = await c.SpendAllKi(KiColor.Red);
            await c.Attack(c[V.Damage] + c[V.PerKi] * spent);
        });

    // ---- 青龍 ----

    /// <summary>燕の三連</summary>
    public static readonly CardSpec SwallowTriple = new("SwallowTriple", Blue, Attack, Common, 1,
        new Dictionary<string, Num> { [V.Damage] = new(3, 4), [V.Hits] = 3 },
        c => c.Attack(c[V.Damage], c[V.Hits]));

    /// <summary>受け流し</summary>
    public static readonly CardSpec FlowingParry = new("FlowingParry", Blue, Skill, Common, 1,
        new Dictionary<string, Num> { [V.Block] = new(4, 6), [V.Hits] = 2 },
        async c =>
        {
            for (var i = 0; i < c[V.Hits]; i++) await c.GainBlock(c[V.Block]);
        });

    /// <summary>青龍・百裂</summary>
    public static readonly CardSpec BlueDragonFlurry = new("BlueDragonFlurry", Blue, Attack, Uncommon, 2,
        new Dictionary<string, Num> { [V.Damage] = new(4, 5), [V.Hits] = 2 },
        async c =>
        {
            var spent = await c.SpendAllKi(KiColor.Blue);
            await c.Attack(c[V.Damage], c[V.Hits] + spent);
        });

    // ---- 紫龍 ----

    /// <summary>双龍掌</summary>
    public static readonly CardSpec TwinDragonPalm = new("TwinDragonPalm", Purple, Attack, Common, 1,
        new Dictionary<string, Num> { [V.Damage] = new(5, 7), [V.Hits] = 3 },
        c => c.Attack(c[V.Damage], c[V.Hits]))
    { RedCost = 1, BlueCost = 1 };

    /// <summary>紅蒼連打</summary>
    public static readonly CardSpec CrimsonAzureCombo = new("CrimsonAzureCombo", Purple, Attack, Common, 1,
        new Dictionary<string, Num> { [V.Damage] = new(6, 8), [V.Hits] = 2, [V.Energy] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage], c[V.Hits]);
            if (c.CrossingsThisTurn > 0) await c.GainEnergy(c[V.Energy]);
        })
    { RedCost = 1, BlueCost = 1, IsPrimed = s => s.CrossingsThisTurn > 0 };

    // ---- 共通 ----

    /// <summary>息合わせ</summary>
    public static readonly CardSpec InSync = new("InSync", Neutral, Skill, Common, 0,
        new Dictionary<string, Num> { [V.RedKi] = 1, [V.BlueKi] = 1, [V.Block] = new(0, 3) },
        async c =>
        {
            await c.GainKi(KiColor.Red, c[V.RedKi]);
            await c.GainKi(KiColor.Blue, c[V.BlueKi]);
            if (c[V.Block] > 0) await c.GainBlock(c[V.Block]);
        });

    /// <summary>背中合わせ</summary>
    public static readonly CardSpec BackToBack = new("BackToBack", Neutral, Skill, Common, 1,
        new Dictionary<string, Num> { [V.Block] = new(8, 11) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Harmony();
        });

    public static readonly IReadOnlyList<CardSpec> All =
    [
        Strike, Defend, CrushingFist, FlowingStrikes,
        CoiledPunch, IronStance, RedDragonSkybreaker,
        SwallowTriple, FlowingParry, BlueDragonFlurry,
        TwinDragonPalm, CrimsonAzureCombo,
        InSync, BackToBack,
    ];

    public static readonly IReadOnlyList<CardSpec> StartingDeck =
        [Strike, Strike, Strike, Strike, Defend, Defend, Defend, Defend, CrushingFist, FlowingStrikes];
}

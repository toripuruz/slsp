using TwinDragons.Rules;
using static TwinDragons.Rules.DragonType;
using static TwinDragons.Rules.Kata;
using static TwinDragons.Rules.SpecKind;
using static TwinDragons.Rules.SpecRarity;
using Vars = System.Collections.Generic.Dictionary<string, TwinDragons.Rules.Num>;

namespace TwinDragons.Simulator;

/// <summary>
/// 試作中の「型の版」。気を使わず、最後に使った型と色が次のターンに残る(構え)。赤龍は同じ型を重ねるほど、青龍は型の種類が多いほど、紫龍は交差するほど強くなる。
/// 採用が決まるまではMODに入れず、シミュレーターとスマホ版だけで使う。説明文は kata.json。
/// </summary>
public static class KataCards
{
    public const int PendantBlock = 5;

    /// <summary>対の龍佩</summary>
    public static readonly PowerSpec Pendant = new("KataPendant")
    {
        AfterCard = (p, card) => card.Crossed && p.CrossingsThisTurn == 1 ? p.GainBlock(p.Amount) : Task.CompletedTask,
    };

    // ---- 初期デッキ ----

    // ストライクと防御には、型も色も付けない
    public static readonly CardSpec Strike = new("KataStrike", Neutral, Attack, Basic, 1,
        new Vars { [V.Damage] = new(6, 9) }, c => c.Attack(c[V.Damage]));
    public static readonly CardSpec Defend = new("KataDefend", Neutral, Skill, Basic, 1,
        new Vars { [V.Block] = new(5, 8) }, c => c.GainBlock(c[V.Block]));

    /// <summary>先駆け。後詰めと山札から呼び合う。捨て札からも呼べると、2枚だけで回り続けてしまう。</summary>
    public static readonly CardSpec Vanguard = new("KataVanguard", Red, Attack, Basic, 1,
        new Vars { [V.Damage] = new(8, 11) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.FetchFromDraw("KataRearguard");
        })
    { Kata = Fist };

    /// <summary>後詰め</summary>
    public static readonly CardSpec Rearguard = new("KataRearguard", Blue, Skill, Basic, 1,
        new Vars { [V.Block] = new(7, 10) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.FetchFromDraw("KataVanguard");
        })
    { Kata = Palm };

    // ---- 赤龍: 同じ型を重ねる。軽いカードは型を決め、重いカードは直前の型を引き継ぐ ----

    /// <summary>突き込み</summary>
    public static readonly CardSpec DrivingPunch = Hit("KataDrivingPunch", Red, Fist, Common, 1, new(9, 12));

    /// <summary>踏み込み</summary>
    public static readonly CardSpec StepIn = Hit("KataStepIn", Red, Kick, Common, 0, new(5, 8));

    /// <summary>崩拳。構えがあれば1回は重なるので、2回以上重ねた時に強くなるようにしてある。</summary>
    public static readonly CardSpec CrushingFist = Hit("KataCrushingFist", Red, null, Common, 2, new(10, 13),
        (V.PerSame, new(8, 10)), PerSame, s => s.SameKataThisTurn >= 2);

    /// <summary>踏ん張り</summary>
    public static readonly CardSpec DigIn = Guard("KataDigIn", Red, Common, 1, new(5, 7),
        (V.PerSame, new(3, 4)), PerSame, s => s.SameKataThisTurn >= 2) with { Kata = null, InheritsKata = true };

    /// <summary>踵落とし</summary>
    public static readonly CardSpec AxeKick = new("KataAxeKick", Red, Attack, Uncommon, 2,
        new Vars { [V.Damage] = new(14, 19), [V.Vulnerable] = 1 },
        async c =>
        {
            var stacks = c.SameKataThisTurn;
            await c.Attack(c[V.Damage]);
            if (stacks > 0) await c.ApplyVulnerable(c[V.Vulnerable] * stacks);
        })
    { InheritsKata = true, TargetsAll = true, IsPrimed = s => s.SameKataThisTurn >= 2 };

    /// <summary>一意専心</summary>
    public static readonly CardSpec SingleMind = PowerCard("KataSingleMind", Red, Fist, Uncommon, 1, new(4, 6),
        new("KataSingleMindPower") { DamageBonus = (amount, card) => card.RepeatsKata ? amount : 0 });

    // ---- 青龍: 型の種類を増やす ----

    /// <summary>掌打</summary>
    public static readonly CardSpec PalmStrike = Hit("KataPalmStrike", Blue, Palm, Common, 1, new(7, 8),
        (V.PerKind, new(2, 3)), PerKind, Varied);

    /// <summary>旋脚</summary>
    public static readonly CardSpec WhirlKick = new("KataWhirlKick", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(8, 11), [V.Draw] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            if (c.KataKindsThisTurn >= 2) await c.Draw(c[V.Draw]);
        })
    { Kata = Kick, IsPrimed = s => s.KataKindsThisTurn >= 2 };

    /// <summary>円の歩法</summary>
    public static readonly CardSpec CircleStep = Guard("KataCircleStep", Blue, Common, 1, new(5, 6),
        (V.PerKind, new(2, 3)), PerKind, Varied);

    /// <summary>演武</summary>
    public static readonly CardSpec Demonstration = new("KataDemonstration", Blue, Skill, Uncommon, 0,
        new Vars { [V.Draw] = 1, [V.Bonus] = new(1, 2), [V.Kinds] = 3 },
        c => c.Draw(c[V.Draw] + (Varied(c) ? c[V.Bonus] : 0)))
    { Kata = Step, IsPrimed = Varied };

    /// <summary>奥義</summary>
    public static readonly CardSpec SecretArt = new("KataSecretArt", Blue, Attack, Rare, 2,
        new Vars { [V.Damage] = new(18, 23), [V.Kinds] = 3 },
        c => c.Attack(c[V.Damage] + (Varied(c) ? c[V.Damage] : 0)))
    { Kata = Palm, IsPrimed = Varied, Extra = s => Varied(s) ? s[V.Damage] : 0 };

    /// <summary>千変万化</summary>
    public static readonly CardSpec EndlessForms = PowerCard("KataEndlessForms", Blue, Palm, Uncommon, 1, new(2, 3),
        new("KataEndlessFormsPower") { AfterCard = (p, card) => card.NewKata ? p.DamageAllEnemies(p.Amount) : Task.CompletedTask });

    // ---- 紫龍: 赤龍と青龍を交互に使う ----

    /// <summary>双龍掌。赤龍と青龍のカードが足りない時でも、交差を起こせる。</summary>
    public static readonly CardSpec TwinDragonPalm = Hit("KataTwinDragonPalm", Purple, Palm, Common, 1, new(8, 11)) with { AlwaysCrosses = true };

    /// <summary>紅蒼脚</summary>
    public static readonly CardSpec CrimsonAzureKick = new("KataCrimsonAzureKick", Purple, Attack, Common, 1,
        new Vars { [V.Damage] = new(8, 11), [V.Energy] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            if (Crossed(c)) await c.GainEnergy(c[V.Energy]);
        })
    { Kata = Kick, IsPrimed = Crossed };

    /// <summary>円環の歩み</summary>
    public static readonly CardSpec CircleWalk = Guard("KataCircleWalk", Purple, Common, 1, new(6, 8),
        (V.PerTurnCross, new(4, 5)), PerTurnCross, Crossed);

    /// <summary>陰陽掌。戦闘が長引くほど重くなる。</summary>
    public static readonly CardSpec YinYangPalm = Hit("KataYinYangPalm", Purple, Palm, Uncommon, 1, new(7, 9),
        (V.PerCross, new(2, 3)), s => s[V.PerCross] * s.CrossingsThisCombat, s => s.CrossingsThisCombat > 0);

    /// <summary>共鳴</summary>
    public static readonly CardSpec Resonance = PowerCard("KataResonance", Purple, Palm, Uncommon, 1, new(3, 5),
        new("KataResonancePower") { AfterCard = (p, card) => card.Crossed ? p.DamageAllEnemies(p.Amount) : Task.CompletedTask });

    /// <summary>紫龍・天衝</summary>
    public static readonly CardSpec Ascension = Hit("KataAscension", Purple, Fist, Rare, 2, new(16, 20),
        (V.PerTurnCross, new(12, 15)), PerTurnCross, Crossed);

    public static readonly IReadOnlyList<CardSpec> All =
    [
        Strike, Defend, Vanguard, Rearguard,
        DrivingPunch, StepIn, CrushingFist, DigIn, AxeKick, SingleMind,
        PalmStrike, WhirlKick, CircleStep, Demonstration, SecretArt, EndlessForms,
        TwinDragonPalm, CrimsonAzureKick, CircleWalk, YinYangPalm, Resonance, Ascension,
    ];

    public static readonly IReadOnlyList<CardSpec> StartingDeck =
        [Strike, Strike, Strike, Strike, Defend, Defend, Defend, Defend, Vanguard, Rearguard];

    /// <summary>初期デッキに足す8枚。紫龍だけでは交差できないので、軽い赤龍と青龍を混ぜる。</summary>
    public static readonly (string Name, CardSpec[] Added)[] Decks =
    [
        ("初期", []),
        ("赤龍", [DrivingPunch, DrivingPunch, StepIn, StepIn, CrushingFist, AxeKick, SingleMind, DigIn]),
        ("青龍", [PalmStrike, PalmStrike, WhirlKick, WhirlKick, CircleStep, EndlessForms, Demonstration, SecretArt]),
        ("紫龍", [TwinDragonPalm, CrimsonAzureKick, CircleWalk, YinYangPalm, Resonance, Ascension, StepIn, PalmStrike]),
    ];

    private static bool Varied(ICardState s) => s.KataKindsThisTurn >= 3;
    private static bool Crossed(ICardState s) => s.CrossingsThisTurn > 0;
    private static int PerSame(ICardState s) => s[V.PerSame] * s.SameKataThisTurn;
    private static int PerKind(ICardState s) => s[V.PerKind] * s.KataKindsThisTurn;
    private static int PerTurnCross(ICardState s) => s[V.PerTurnCross] * s.CrossingsThisTurn;

    private static CardSpec Hit(string name, DragonType type, Kata? kata, SpecRarity rarity, int cost, Num damage,
        (string Var, Num Amount)? grows = null, Func<ICardState, int>? extra = null, Func<ICardState, bool>? primed = null) =>
        new(name, type, Attack, rarity, cost, With(V.Damage, damage, grows), c => c.Attack(c[V.Damage] + (extra?.Invoke(c) ?? 0)))
        { Kata = kata, InheritsKata = kata == null, Extra = extra, IsPrimed = primed };

    private static CardSpec Guard(string name, DragonType type, SpecRarity rarity, int cost, Num block,
        (string Var, Num Amount)? grows = null, Func<ICardState, int>? extra = null, Func<ICardState, bool>? primed = null) =>
        new(name, type, Skill, rarity, cost, With(V.Block, block, grows), c => c.GainBlock(c[V.Block] + (extra?.Invoke(c) ?? 0)))
        { Kata = Step, Extra = extra, IsPrimed = primed };

    private static Vars With(string var, Num amount, (string Var, Num Amount)? grows)
    {
        var vars = new Vars { [var] = amount };
        if (grows is { } g) vars[g.Var] = g.Amount;
        return vars;
    }

    private static CardSpec PowerCard(string name, DragonType type, Kata kata, SpecRarity rarity, int cost, Num amount, PowerSpec power) =>
        new(name, type, Power, rarity, cost, new Vars { [V.Power] = amount }, c => c.GainPower(power, c[V.Power]))
        { Power = power, Kata = kata };
}

using TwinDragons.Rules;
using static TwinDragons.Rules.DragonType;
using static TwinDragons.Rules.SpecKind;
using static TwinDragons.Rules.SpecRarity;
using Vars = System.Collections.Generic.Dictionary<string, TwinDragons.Rules.Num>;

namespace TwinDragons.Simulator;

/// <summary>
/// 試作中の「兄妹の版」。使ったカードの持ち主が前に立ち、ターンの終わりに前にいる方がもう一度動く。
/// 赤龍は妹、青龍は兄、紫龍は二人のカードで、紫龍を使うと必ず入れ替わる。共通のカードでは入れ替わらない。
/// 前に出るのはカードの効果より先なので、入れ替わりの数には今のカードも入る。説明文は duo.json。
/// </summary>
public static class DuoCards
{
    public const int StartBlow = 4, StartRead = 1;

    // ---- 初期レリック「対の龍佩」の2つの働き。阿吽の呼吸があれば、前にいない方も動く ----

    /// <summary>妹の一撃</summary>
    public static readonly PowerSpec SisterBlow = new("DuoSisterBlow")
    {
        TurnEnd = p => Acts(p, Red) ? p.DamageAllEnemies(p.Amount) : Task.CompletedTask,
    };

    /// <summary>兄の読み</summary>
    public static readonly PowerSpec BrotherRead = new("DuoBrotherRead")
    {
        TurnEnd = p => Acts(p, Blue) ? p.DrawNextTurn(p.Amount) : Task.CompletedTask,
    };

    // ---- 初期デッキ ----

    public static readonly CardSpec Strike = Hit("DuoStrike", Neutral, Basic, 1, new(6, 9));
    public static readonly CardSpec Defend = Guard("DuoDefend", Neutral, Basic, 1, new(5, 8));

    /// <summary>先駆け。後詰めと山札から呼び合い、どちらで締めるかを1ターン目から選べるようにする。</summary>
    public static readonly CardSpec Vanguard = new("DuoVanguard", Red, Attack, Basic, 1,
        new Vars { [V.Damage] = new(8, 11) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.FetchFromDraw("DuoRearguard");
        });

    /// <summary>後詰め</summary>
    public static readonly CardSpec Rearguard = new("DuoRearguard", Blue, Skill, Basic, 1,
        new Vars { [V.Block] = new(7, 10) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.FetchFromDraw("DuoVanguard");
        });

    // ---- 赤龍: 妹で締め続け、妹の一撃を育てる ----

    /// <summary>突き込み</summary>
    public static readonly CardSpec DrivingPunch = Hit("DuoDrivingPunch", Red, Common, 1, new(9, 12));
    /// <summary>踏み込み</summary>
    public static readonly CardSpec StepIn = Hit("DuoStepIn", Red, Common, 0, new(5, 8));

    /// <summary>震脚。妹の一撃が育つことを、コモンのうちから見せる。</summary>
    public static readonly CardSpec Stomp = new("DuoStomp", Red, Attack, Common, 1,
        new Vars { [V.Damage] = new(6, 8), [V.Blow] = new(2, 3) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.GainPower(SisterBlow, c[V.Blow]);
        });

    /// <summary>十八番</summary>
    public static readonly CardSpec Signature = Hit("DuoSignature", Red, Common, 2, new(10, 13),
        (V.PerDeck, new(3, 4)), s => s[V.PerDeck] * s.Deck.Reds);

    /// <summary>渾身の一撃</summary>
    public static readonly CardSpec AllOut = Hit("DuoAllOut", Red, Uncommon, 2, new(14, 19), null, s => s.AmountOf(SisterBlow));

    /// <summary>へこたれない</summary>
    public static readonly CardSpec Undaunted = new("DuoUndaunted", Red, Skill, Uncommon, 1,
        new Vars { [V.Block] = new(6, 8), [V.Bonus] = new(5, 6) },
        c => c.GainBlock(c[V.Block] + (c.SwitchesFront ? 0 : c[V.Bonus])))
    { IsPrimed = s => !s.SwitchesFront, Extra = s => s.SwitchesFront ? 0 : s[V.Bonus] };

    /// <summary>一意専心</summary>
    public static readonly CardSpec SingleMind = PowerCard("DuoSingleMind", Red, Uncommon, 1, new(2, 3),
        new("DuoSingleMindPower")
        {
            TurnEnd = p => p.Front == Red ? p.GainPower(SisterBlow, p.Amount) : Task.CompletedTask,
        });

    /// <summary>赤龍・落日</summary>
    public static readonly CardSpec Sunset = new("DuoSunset", Red, Attack, Rare, 1,
        new Vars { [V.Hits] = new(2, 3) }, c => c.Attack(c.AmountOf(SisterBlow), c[V.Hits]));

    // ---- 青龍: 兄で締めて手札を増やし、増えた手札を力にする ----

    /// <summary>掌打</summary>
    public static readonly CardSpec PalmStrike = new("DuoPalmStrike", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(7, 10), [V.Weak] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.ApplyWeak(c[V.Weak]);
        });

    /// <summary>旋脚</summary>
    public static readonly CardSpec WhirlKick = new("DuoWhirlKick", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(7, 10), [V.Draw] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.Draw(c[V.Draw]);
        });

    /// <summary>受け流し。手札が増えることを、コモンのうちから見せる。</summary>
    public static readonly CardSpec Parry = new("DuoParry", Blue, Skill, Common, 1,
        new Vars { [V.Block] = new(7, 10), [V.NextDraw] = 1 },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.DrawNextTurn(c[V.NextDraw]);
        });

    /// <summary>百花繚乱</summary>
    public static readonly CardSpec HundredFlowers = Hit("DuoHundredFlowers", Blue, Common, 2, new(4, 8),
        (V.PerDeck, 2), s => s[V.PerDeck] * s.Deck.Names);

    /// <summary>連環掌</summary>
    public static readonly CardSpec LinkedPalms = Hit("DuoLinkedPalms", Blue, Uncommon, 1, new(5, 6),
        (V.PerHand, new(2, 3)), PerHand);

    /// <summary>円の歩法</summary>
    public static readonly CardSpec CircleStep = Guard("DuoCircleStep", Blue, Uncommon, 1, new(5, 8),
        (V.PerHand, 1), PerHand);

    /// <summary>心眼</summary>
    public static readonly CardSpec MindsEye = new("DuoMindsEye", Blue, Power, Uncommon, 1,
        new Vars { [V.Power] = new(1, 2) }, c => c.GainPower(BrotherRead, c[V.Power]));

    /// <summary>千変万化</summary>
    public static readonly CardSpec ThousandArts = PowerCard("DuoThousandArts", Blue, Uncommon, 1, new(1, 2),
        new("DuoThousandArtsPower")
        {
            AfterCard = (p, _) => p.DamageAllEnemies(p.Amount),
            TurnEnd = p => p.Front == Blue ? p.GainPower(ThousandArts!.Power!, 1) : Task.CompletedTask,
        });

    /// <summary>青龍・千手</summary>
    public static readonly CardSpec ThousandHands = Hit("DuoThousandHands", Blue, Rare, 2, new(10, 12),
        (V.PerHand, new(5, 7)), PerHand);

    // ---- 紫龍: 何度も入れ替わる ----

    /// <summary>早替わり</summary>
    public static readonly CardSpec QuickChange = Guard("DuoQuickChange", Purple, Common, 0, new(4, 7));

    /// <summary>双龍掌</summary>
    public static readonly CardSpec TwinDragonPalm = Hit("DuoTwinDragonPalm", Purple, Common, 1, new(5, 7),
        (V.PerTurnCross, new(3, 4)), PerSwitch);

    /// <summary>背中合わせ</summary>
    public static readonly CardSpec BackToBack = new("DuoBackToBack", Purple, Attack, Common, 1,
        new Vars { [V.Block] = new(6, 8), [V.Damage] = new(5, 7) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Attack(c[V.Damage]);
        });

    /// <summary>比翼連理</summary>
    public static readonly CardSpec PairedWings = Hit("DuoPairedWings", Purple, Common, 1, new(7, 9),
        (V.PerDeck, new(2, 3)), s => s[V.PerDeck] * s.Deck.Pairs);

    /// <summary>紅蒼脚</summary>
    public static readonly CardSpec CrimsonAzureKick = new("DuoCrimsonAzureKick", Purple, Attack, Uncommon, 1,
        new Vars { [V.Damage] = new(8, 11), [V.Energy] = 1, [V.Kinds] = 2 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            if (Often(c)) await c.GainEnergy(c[V.Energy]);
        })
    { IsPrimed = Often };

    /// <summary>円環の歩み</summary>
    public static readonly CardSpec CircleWalk = Guard("DuoCircleWalk", Purple, Uncommon, 1, new(4, 5),
        (V.PerTurnCross, new(3, 4)), PerSwitch);

    /// <summary>陰陽掌</summary>
    public static readonly CardSpec YinYangPalm = Hit("DuoYinYangPalm", Purple, Uncommon, 1, new(6, 10),
        (V.PerCross, 1), s => s[V.PerCross] * s.CrossingsThisCombat);

    /// <summary>共鳴</summary>
    public static readonly CardSpec Resonance = PowerCard("DuoResonance", Purple, Uncommon, 1, new(2, 3),
        new("DuoResonancePower")
        {
            AfterCard = (p, card) => card.Crossed ? p.DamageAllEnemies(p.Amount) : Task.CompletedTask,
            TurnEnd = p => p.CrossingsThisTurn >= 2 ? p.GainPower(Resonance!.Power!, 1) : Task.CompletedTask,
        });

    /// <summary>紫龍・天衝</summary>
    public static readonly CardSpec Ascension = Hit("DuoAscension", Purple, Rare, 2, new(12, 16),
        (V.PerTurnCross, new(8, 10)), PerSwitch);

    /// <summary>阿吽の呼吸</summary>
    public static readonly CardSpec Unison = new("DuoUnison", Purple, Power, Rare, 2,
        new Vars(), c => c.GainPower(Unison!.Power!, 1))
    { Power = new("DuoUnisonPower"), UpgradeCostBy = -1 };

    // ---- 共通: 前に立つ方を変えずに使える ----

    /// <summary>回し蹴り</summary>
    public static readonly CardSpec Roundhouse = Hit("DuoRoundhouse", Neutral, Common, 1, new(8, 11)) with { TargetsAll = true };
    /// <summary>飛び退き</summary>
    public static readonly CardSpec LeapBack = Guard("DuoLeapBack", Neutral, Common, 0, new(4, 7));
    /// <summary>護身</summary>
    public static readonly CardSpec SelfDefense = Guard("DuoSelfDefense", Neutral, Common, 2, new(16, 21));
    /// <summary>深呼吸</summary>
    public static readonly CardSpec DeepBreath = new("DuoDeepBreath", Neutral, Skill, Uncommon, 1,
        new Vars { [V.Draw] = new(3, 4) }, c => c.Draw(c[V.Draw]));

    public static readonly IReadOnlyList<CardSpec> All =
    [
        Strike, Defend, Vanguard, Rearguard,
        DrivingPunch, StepIn, Stomp, Signature, AllOut, Undaunted, SingleMind, Sunset,
        PalmStrike, WhirlKick, Parry, HundredFlowers, LinkedPalms, CircleStep, MindsEye, ThousandArts, ThousandHands,
        QuickChange, TwinDragonPalm, BackToBack, PairedWings, CrimsonAzureKick, CircleWalk, YinYangPalm, Resonance, Ascension, Unison,
        Roundhouse, LeapBack, SelfDefense, DeepBreath,
    ];

    public static readonly IReadOnlyList<CardSpec> StartingDeck =
        [Strike, Strike, Strike, Strike, Defend, Defend, Defend, Defend, Vanguard, Rearguard];

    /// <summary>初期デッキに足す8枚。レアは入れない。</summary>
    public static readonly (string Name, CardSpec[] Added)[] Decks =
    [
        ("初期", []),
        ("赤龍", [DrivingPunch, StepIn, Stomp, Stomp, Signature, AllOut, Undaunted, SingleMind]),
        ("青龍", [PalmStrike, WhirlKick, Parry, HundredFlowers, LinkedPalms, CircleStep, MindsEye, ThousandArts]),
        ("紫龍", [QuickChange, TwinDragonPalm, BackToBack, PairedWings, CrimsonAzureKick, CircleWalk, YinYangPalm, Resonance]),
    ];

    private static bool Acts(IPowerContext p, DragonType side) => p.Front == side || p.Has(Unison.Power!);
    private static bool Often(ICardState s) => s.CrossingsThisTurn >= 2;
    private static int PerHand(ICardState s) => s[V.PerHand] * s.OtherCardsInHand;
    private static int PerSwitch(ICardState s) => s[V.PerTurnCross] * s.CrossingsThisTurn;

    private static CardSpec Hit(string name, DragonType type, SpecRarity rarity, int cost, Num damage,
        (string Var, Num Amount)? grows = null, Func<ICardState, int>? extra = null) =>
        new(name, type, Attack, rarity, cost, With(V.Damage, damage, grows), c => c.Attack(c[V.Damage] + (extra?.Invoke(c) ?? 0)))
        { Extra = extra };

    private static CardSpec Guard(string name, DragonType type, SpecRarity rarity, int cost, Num block,
        (string Var, Num Amount)? grows = null, Func<ICardState, int>? extra = null) =>
        new(name, type, Skill, rarity, cost, With(V.Block, block, grows), c => c.GainBlock(c[V.Block] + (extra?.Invoke(c) ?? 0)))
        { Extra = extra };

    private static Vars With(string var, Num amount, (string Var, Num Amount)? grows)
    {
        var vars = new Vars { [var] = amount };
        if (grows is { } g) vars[g.Var] = g.Amount;
        return vars;
    }

    private static CardSpec PowerCard(string name, DragonType type, SpecRarity rarity, int cost, Num amount, PowerSpec power) =>
        new(name, type, Power, rarity, cost, new Vars { [V.Power] = amount }, c => c.GainPower(power, c[V.Power]))
        { Power = power };
}

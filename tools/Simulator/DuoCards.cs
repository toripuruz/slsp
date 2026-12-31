using TwinDragons.Rules;
using static TwinDragons.Rules.DragonType;
using static TwinDragons.Rules.SpecKind;
using static TwinDragons.Rules.SpecRarity;
using Vars = System.Collections.Generic.Dictionary<string, TwinDragons.Rules.Num>;

namespace TwinDragons.Simulator;

/// <summary>
/// 試作中の「兄妹の版」。赤龍は妹、青龍は兄、紫龍は二人のカード。使ったカードの持ち主が前に立ち、紫龍を使うと必ず交代する。
/// 前にいる方のカードを続けて使うとためが増え、交代する時に、下がる方がためを放つ。ためと交代は、カードの効果より先に起きる。
/// 共通のカードは、どちらにも関わらない。説明文は duo.json。
/// </summary>
public static class DuoCards
{
    public const int StartBlow = 4, StartOpening = 2;

    // ---- 初期レリック「対の龍佩」の2つの働き。阿吽の呼吸があれば、交代のたびに両方が働く ----

    /// <summary>妹の一撃。ため1つごとに、もう1回分強くなる。</summary>
    public static readonly PowerSpec SisterBlow = new("DuoSisterBlow")
    {
        SwitchOut = p => Acts(p, Red) ? p.DamageAllEnemies(p.Amount * (1 + p.Charge)) : Task.CompletedTask,
    };

    /// <summary>隙。次のアタックの1発ごとに乗り、そのアタックで使い切る。</summary>
    public static readonly PowerSpec Opening = new("DuoOpening")
    {
        DamageBonus = (amount, _) => amount,
        AfterCard = (p, card) => card.IsAttack ? p.Lose(p.Amount) : Task.CompletedTask,
    };

    /// <summary>兄の隙</summary>
    public static readonly PowerSpec BrotherRead = new("DuoBrotherRead")
    {
        SwitchOut = async p =>
        {
            if (!Acts(p, Blue)) return;
            await p.Draw(1);
            await p.GainPower(Opening, p.Amount * (1 + p.Charge));
        },
    };

    // ---- 初期デッキ ----

    public static readonly CardSpec Strike = Hit("DuoStrike", Neutral, Basic, 1, new(6, 9));
    public static readonly CardSpec Defend = Guard("DuoDefend", Neutral, Basic, 1, new(5, 8));

    /// <summary>先駆け。後詰めと山札から呼び合い、初期デッキでも交代できるようにする。</summary>
    public static readonly CardSpec Vanguard = new("DuoVanguard", Red, Attack, Basic, 1,
        new Vars { [V.Damage] = new(6, 9) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.FetchFromDraw("DuoRearguard");
        });

    /// <summary>後詰め</summary>
    public static readonly CardSpec Rearguard = new("DuoRearguard", Blue, Skill, Basic, 1,
        new Vars { [V.Block] = new(5, 8) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.FetchFromDraw("DuoVanguard");
        });

    // ---- 赤龍: 妹で長くため、重い一撃を放つ ----

    /// <summary>突き込み</summary>
    public static readonly CardSpec DrivingPunch = Hit("DuoDrivingPunch", Red, Common, 1, new(9, 12));
    /// <summary>踏み込み</summary>
    public static readonly CardSpec StepIn = Hit("DuoStepIn", Red, Common, 0, new(5, 8));

    /// <summary>震脚。妹の一撃が育つことを、コモンのうちから見せる。</summary>
    public static readonly CardSpec Stomp = new("DuoStomp", Red, Attack, Common, 1,
        new Vars { [V.Damage] = new(6, 8), [V.Blow] = new(1, 2) },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.GainPower(SisterBlow, c[V.Blow]);
        });

    /// <summary>任せた！</summary>
    public static readonly CardSpec YourTurn = Hit("DuoYourTurn", Red, Common, 1, new(6, 9)) with { HandsOver = true };

    /// <summary>十八番</summary>
    public static readonly CardSpec Signature = Hit("DuoSignature", Red, Common, 2, new(8, 11),
        (V.PerDeck, new(3, 4)), s => s[V.PerDeck] * s.Deck.Reds);

    /// <summary>渾身の一撃</summary>
    public static readonly CardSpec AllOut = Hit("DuoAllOut", Red, Uncommon, 2, new(10, 13), (V.PerCharge, new(4, 6)), PerCharge);

    /// <summary>へこたれない</summary>
    public static readonly CardSpec Undaunted = Guard("DuoUndaunted", Red, Uncommon, 1, new(6, 8), (V.PerCharge, new(2, 3)), PerCharge);

    /// <summary>一意専心</summary>
    public static readonly CardSpec SingleMind = PowerCard("DuoSingleMind", Red, Uncommon, 1, new(2, 3),
        new("DuoSingleMindPower")
        {
            TurnEnd = p => p.Front == Red ? p.GainPower(SisterBlow, p.Amount) : Task.CompletedTask,
        });

    /// <summary>赤龍・落日。ためを使わずに、妹の一撃を重ねる。</summary>
    public static readonly CardSpec Sunset = Hit("DuoSunset", Red, Rare, 2, new(12, 18), null, s => s.AmountOf(SisterBlow) * (1 + s.Charge));

    // ---- 青龍: 兄で隙を作り、連撃で突く ----

    /// <summary>掌打</summary>
    public static readonly CardSpec PalmStrike = new("DuoPalmStrike", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(7, 10), [V.Weak] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.ApplyWeak(c[V.Weak]);
        });

    // 連撃は、元のダメージを小さくしすぎず、回数が増える効果は作らない

    /// <summary>旋脚</summary>
    public static readonly CardSpec WhirlKick = Combo("DuoWhirlKick", Common, 1, new(4, 6), 2);

    /// <summary>受け流し</summary>
    public static readonly CardSpec Parry = Guard("DuoParry", Blue, Common, 1, new(8, 11));

    /// <summary>引き手</summary>
    public static readonly CardSpec PullingHand = Guard("DuoPullingHand", Blue, Common, 1, new(6, 9)) with { HandsOver = true };

    /// <summary>百花繚乱</summary>
    public static readonly CardSpec HundredFlowers = Hit("DuoHundredFlowers", Blue, Common, 2, new(4, 8),
        (V.PerDeck, 2), s => s[V.PerDeck] * s.Deck.Names);

    /// <summary>連環掌</summary>
    public static readonly CardSpec LinkedPalms = Combo("DuoLinkedPalms", Uncommon, 1, new(4, 5), 3);

    /// <summary>円の歩法</summary>
    public static readonly CardSpec CircleStep = Guard("DuoCircleStep", Blue, Uncommon, 1, new(6, 8), (V.PerCharge, new(2, 3)), PerCharge);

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
    public static readonly CardSpec ThousandHands = Combo("DuoThousandHands", Rare, 2, new(7, 9), 4);

    // ---- 紫龍: 何度も交代する ----

    /// <summary>早替わり</summary>
    public static readonly CardSpec QuickChange = Guard("DuoQuickChange", Purple, Common, 0, new(3, 6));

    /// <summary>双龍掌</summary>
    public static readonly CardSpec TwinDragonPalm = Hit("DuoTwinDragonPalm", Purple, Common, 1, new(5, 7),
        (V.PerTurnCross, new(2, 3)), PerSwitch);

    /// <summary>背中合わせ</summary>
    public static readonly CardSpec BackToBack = new("DuoBackToBack", Purple, Attack, Common, 1,
        new Vars { [V.Block] = new(5, 7), [V.Damage] = new(4, 6) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Attack(c[V.Damage]);
        });

    /// <summary>比翼連理</summary>
    public static readonly CardSpec PairedWings = Hit("DuoPairedWings", Purple, Common, 1, new(6, 8),
        (V.PerDeck, new(2, 3)), s => s[V.PerDeck] * s.Deck.Pairs);

    /// <summary>紅蒼脚</summary>
    public static readonly CardSpec CrimsonAzureKick = new("DuoCrimsonAzureKick", Purple, Attack, Uncommon, 1,
        new Vars { [V.Damage] = new(7, 10), [V.Energy] = 1, [V.Kinds] = 2 },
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
    public static readonly CardSpec YinYangPalm = Hit("DuoYinYangPalm", Purple, Uncommon, 1, new(5, 9),
        (V.PerCross, 1), s => s[V.PerCross] * s.CrossingsThisCombat);

    /// <summary>共鳴</summary>
    public static readonly CardSpec Resonance = PowerCard("DuoResonance", Purple, Uncommon, 1, new(2, 3),
        new("DuoResonancePower")
        {
            SwitchOut = p => p.DamageAllEnemies(p.Amount),
            TurnEnd = p => p.CrossingsThisTurn >= 2 ? p.GainPower(Resonance!.Power!, 1) : Task.CompletedTask,
        });

    /// <summary>紫龍・天衝</summary>
    public static readonly CardSpec Ascension = Hit("DuoAscension", Purple, Rare, 2, new(12, 16),
        (V.PerTurnCross, new(6, 8)), PerSwitch);

    /// <summary>阿吽の呼吸</summary>
    public static readonly CardSpec Unison = new("DuoUnison", Purple, Power, Rare, 2,
        new Vars(), c => c.GainPower(Unison!.Power!, 1))
    { Power = new("DuoUnisonPower"), UpgradeCostBy = -1 };

    // ---- 共通: 交代もためも起こさない ----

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
        DrivingPunch, StepIn, Stomp, YourTurn, Signature, AllOut, Undaunted, SingleMind, Sunset,
        PalmStrike, WhirlKick, Parry, PullingHand, HundredFlowers, LinkedPalms, CircleStep, MindsEye, ThousandArts, ThousandHands,
        QuickChange, TwinDragonPalm, BackToBack, PairedWings, CrimsonAzureKick, CircleWalk, YinYangPalm, Resonance, Ascension, Unison,
        Roundhouse, LeapBack, SelfDefense, DeepBreath,
    ];

    public static readonly IReadOnlyList<CardSpec> StartingDeck =
        [Strike, Strike, Strike, Strike, Defend, Defend, Defend, Defend, Vanguard, Rearguard];

    /// <summary>初期デッキに足す8枚。レアは入れない。</summary>
    public static readonly (string Name, CardSpec[] Added)[] Decks =
    [
        ("初期", []),
        ("赤龍", [DrivingPunch, StepIn, Stomp, YourTurn, Signature, AllOut, Undaunted, SingleMind]),
        ("青龍", [PalmStrike, WhirlKick, Parry, PullingHand, LinkedPalms, CircleStep, MindsEye, ThousandArts]),
        ("紫龍", [QuickChange, TwinDragonPalm, BackToBack, PairedWings, CrimsonAzureKick, CircleWalk, YinYangPalm, Resonance]),
    ];

    private static bool Acts(IPowerContext p, DragonType side) => p.Front == side || p.Has(Unison.Power!);
    private static bool Often(ICardState s) => s.CrossingsThisTurn >= 2;
    private static int PerCharge(ICardState s) => s[V.PerCharge] * s.Charge;
    private static int PerSwitch(ICardState s) => s[V.PerTurnCross] * s.CrossingsThisTurn;

    private static CardSpec Hit(string name, DragonType type, SpecRarity rarity, int cost, Num damage,
        (string Var, Num Amount)? grows = null, Func<ICardState, int>? extra = null) =>
        new(name, type, Attack, rarity, cost, With(V.Damage, damage, grows), c => c.Attack(c[V.Damage] + (extra?.Invoke(c) ?? 0)))
        { Extra = extra };

    private static CardSpec Combo(string name, SpecRarity rarity, int cost, Num damage, int hits) =>
        new(name, Blue, Attack, rarity, cost, new Vars { [V.Damage] = damage, [V.Hits] = hits }, c => c.Attack(c[V.Damage], c[V.Hits]));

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

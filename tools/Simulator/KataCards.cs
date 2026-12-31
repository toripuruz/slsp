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

    // コモンは、どれも単体で使える(デッキの中身で伸びるものは含む)。使う順番などの条件で強くなるカードはアンコモン以上に置く。

    // ---- 赤龍: 同じ型を重ねる ----

    /// <summary>突き込み</summary>
    public static readonly CardSpec DrivingPunch = Hit("KataDrivingPunch", Red, Fist, Common, 1, new(9, 12));

    /// <summary>踏み込み</summary>
    public static readonly CardSpec StepIn = Hit("KataStepIn", Red, Kick, Common, 0, new(5, 8));

    /// <summary>崩拳</summary>
    public static readonly CardSpec CrushingFist = Hit("KataCrushingFist", Red, Fist, Common, 2, new(19, 25));

    /// <summary>踵落とし</summary>
    public static readonly CardSpec AxeKick = new("KataAxeKick", Red, Attack, Common, 2,
        new Vars { [V.Damage] = new(13, 17), [V.Vulnerable] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.ApplyVulnerable(c[V.Vulnerable]);
        })
    { Kata = Kick, TargetsAll = true };

    /// <summary>十八番。1つの型に寄せて集めるほど強い。</summary>
    public static readonly CardSpec Signature = Hit("KataSignature", Red, null, Common, 2, new(11, 14),
        (V.PerDeck, new(3, 4)), s => s[V.PerDeck] * s.Deck.MostKata);

    // 直前の型を引き継ぐカードは、特定の技に見えない名前にする。
    // 構えがあれば1回は重なるので、2回以上重ねた時に強くなるようにしてある。

    /// <summary>渾身の一撃</summary>
    public static readonly CardSpec AllOut = Hit("KataAllOut", Red, null, Uncommon, 2, new(12, 15),
        (V.PerSame, new(8, 10)), PerSame, s => s.SameKataThisTurn >= 2);

    /// <summary>へこたれない</summary>
    public static readonly CardSpec Undaunted = Guard("KataUndaunted", Red, Uncommon, 1, new(5, 7),
        (V.PerSame, new(3, 4)), PerSame, s => s.SameKataThisTurn >= 2) with { Kata = null, InheritsKata = true };

    /// <summary>極み。型ごとに別々に貯まる。一意専心で増え、戦闘が終わるまで残る。</summary>
    public static readonly PowerSpec[] Mastery = [.. Enum.GetValues<Kata>().Select(kata => new PowerSpec($"KataMastery{kata}Power")
    {
        DamageBonus = (amount, card) => card.Kata == kata ? amount : 0,
    })];

    /// <summary>一意専心。同じ型にこだわるほど、その型が戦闘中ずっと重くなる。</summary>
    public static readonly CardSpec SingleMind = PowerCard("KataSingleMind", Red, Fist, Uncommon, 1, new(2, 3),
        new("KataSingleMindPower")
        {
            AfterCard = (p, card) => card is { RepeatsKata: true, Kata: { } kata } ? p.GainPower(Mastery[(int)kata], p.Amount) : Task.CompletedTask,
        });

    // ---- 青龍: 型の種類を増やす ----

    /// <summary>掌打</summary>
    public static readonly CardSpec PalmStrike = new("KataPalmStrike", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(7, 10), [V.Weak] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.ApplyWeak(c[V.Weak]);
        })
    { Kata = Palm };

    /// <summary>旋脚</summary>
    public static readonly CardSpec WhirlKick = new("KataWhirlKick", Blue, Attack, Common, 1,
        new Vars { [V.Damage] = new(7, 10), [V.Draw] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            await c.Draw(c[V.Draw]);
        })
    { Kata = Kick };

    /// <summary>受け流し</summary>
    public static readonly CardSpec Parry = Guard("KataParry", Blue, Common, 1, new(8, 11));

    /// <summary>百花繚乱。違うカードを集めるほど強い。</summary>
    public static readonly CardSpec HundredFlowers = Hit("KataHundredFlowers", Blue, Palm, Common, 2, new(4, 8),
        (V.PerDeck, 2), s => s[V.PerDeck] * s.Deck.Names);

    /// <summary>連環掌</summary>
    public static readonly CardSpec LinkedPalms = Hit("KataLinkedPalms", Blue, Palm, Uncommon, 1, new(6, 7),
        (V.PerKind, new(3, 4)), PerKind, Varied);

    /// <summary>円の歩法</summary>
    public static readonly CardSpec CircleStep = Guard("KataCircleStep", Blue, Uncommon, 1, new(5, 6),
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

    /// <summary>千変万化。型を3種類以上使ったターンごとに、ダメージが育つ。</summary>
    public static readonly CardSpec EndlessForms = PowerCard("KataEndlessForms", Blue, Palm, Uncommon, 1, new(2, 3),
        new("KataEndlessFormsPower")
        {
            AfterCard = (p, card) => card.NewKata ? p.DamageAllEnemies(p.Amount) : Task.CompletedTask,
            TurnEnd = p => p.KataKindsThisTurn >= 3 ? p.GainPower(EndlessForms!.Power!, 1) : Task.CompletedTask,
        });

    // ---- 紫龍: 赤龍と青龍を交互に使う ----

    /// <summary>双龍掌。赤龍と青龍のカードが足りない時でも、交差を起こせる。</summary>
    public static readonly CardSpec TwinDragonPalm = Hit("KataTwinDragonPalm", Purple, Palm, Common, 1, new(8, 11)) with { AlwaysCrosses = true };

    /// <summary>背中合わせ</summary>
    public static readonly CardSpec BackToBack = new("KataBackToBack", Purple, Attack, Common, 1,
        new Vars { [V.Block] = new(6, 8), [V.Damage] = new(5, 7) },
        async c =>
        {
            await c.GainBlock(c[V.Block]);
            await c.Attack(c[V.Damage]);
        })
    { Kata = Step };

    /// <summary>比翼連理。赤龍と青龍を同じくらい集めるほど強い。</summary>
    public static readonly CardSpec PairedWings = Hit("KataPairedWings", Purple, Kick, Common, 1, new(6, 7),
        (V.PerDeck, new(2, 3)), s => s[V.PerDeck] * s.Deck.Pairs);

    /// <summary>紅蒼脚</summary>
    public static readonly CardSpec CrimsonAzureKick = new("KataCrimsonAzureKick", Purple, Attack, Uncommon, 1,
        new Vars { [V.Damage] = new(8, 11), [V.Energy] = 1 },
        async c =>
        {
            await c.Attack(c[V.Damage]);
            if (Crossed(c)) await c.GainEnergy(c[V.Energy]);
        })
    { Kata = Kick, IsPrimed = Crossed };

    /// <summary>円環の歩み</summary>
    public static readonly CardSpec CircleWalk = Guard("KataCircleWalk", Purple, Uncommon, 1, new(6, 8),
        (V.PerTurnCross, new(4, 5)), PerTurnCross, Crossed);

    /// <summary>陰陽掌。戦闘が長引くほど重くなる。</summary>
    public static readonly CardSpec YinYangPalm = Hit("KataYinYangPalm", Purple, Palm, Uncommon, 1, new(7, 9),
        (V.PerCross, new(2, 3)), s => s[V.PerCross] * s.CrossingsThisCombat, s => s.CrossingsThisCombat > 0);

    /// <summary>共鳴。交差するたびに、次の共鳴が大きくなる。</summary>
    public static readonly CardSpec Resonance = PowerCard("KataResonance", Purple, Palm, Uncommon, 1, new(2, 4),
        new("KataResonancePower")
        {
            AfterCard = async (p, card) =>
            {
                if (!card.Crossed) return;
                await p.DamageAllEnemies(p.Amount);
                await p.GainPower(Resonance!.Power!, 1);
            },
        });

    /// <summary>紫龍・天衝</summary>
    public static readonly CardSpec Ascension = Hit("KataAscension", Purple, Fist, Rare, 2, new(16, 20),
        (V.PerTurnCross, new(12, 15)), PerTurnCross, Crossed);

    // ---- 共通: どの軸でも同じように働く。型はあるが、色はない ----

    /// <summary>回し蹴り</summary>
    public static readonly CardSpec Roundhouse = Hit("KataRoundhouse", Neutral, Kick, Common, 1, new(8, 11)) with { TargetsAll = true };

    /// <summary>飛び退き</summary>
    public static readonly CardSpec LeapBack = Guard("KataLeapBack", Neutral, Common, 0, new(4, 7));

    /// <summary>護身</summary>
    public static readonly CardSpec SelfDefense = Guard("KataSelfDefense", Neutral, Common, 2, new(16, 21));

    /// <summary>深呼吸</summary>
    public static readonly CardSpec DeepBreath = new("KataDeepBreath", Neutral, Skill, Uncommon, 1,
        new Vars { [V.Draw] = new(3, 4) }, c => c.Draw(c[V.Draw]))
    { Kata = Step };

    public static readonly IReadOnlyList<CardSpec> All =
    [
        Strike, Defend, Vanguard, Rearguard,
        DrivingPunch, StepIn, CrushingFist, AxeKick, Signature, AllOut, Undaunted, SingleMind,
        PalmStrike, WhirlKick, Parry, HundredFlowers, LinkedPalms, CircleStep, Demonstration, SecretArt, EndlessForms,
        TwinDragonPalm, BackToBack, PairedWings, CrimsonAzureKick, CircleWalk, YinYangPalm, Resonance, Ascension,
        Roundhouse, LeapBack, SelfDefense, DeepBreath,
    ];

    public static readonly IReadOnlyList<CardSpec> StartingDeck =
        [Strike, Strike, Strike, Strike, Defend, Defend, Defend, Defend, Vanguard, Rearguard];

    /// <summary>初期デッキに足す8枚。紫龍だけでは交差できないので、軽い赤龍と青龍を混ぜる。</summary>
    public static readonly (string Name, CardSpec[] Added)[] Decks =
    [
        ("初期", []),
        ("赤龍", [DrivingPunch, Signature, StepIn, CrushingFist, AxeKick, AllOut, Undaunted, SingleMind]),
        ("青龍", [PalmStrike, WhirlKick, HundredFlowers, Parry, LinkedPalms, CircleStep, EndlessForms, Demonstration]),
        ("紫龍", [TwinDragonPalm, PairedWings, CrimsonAzureKick, CircleWalk, YinYangPalm, Resonance, DrivingPunch, PalmStrike]),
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

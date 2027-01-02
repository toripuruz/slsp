namespace TwinDragons.Rules;

/// <summary>通常時と強化後の数値。</summary>
public readonly record struct Num(int Base, int Upgraded)
{
    public int Delta => Upgraded - Base;
    public int For(bool upgraded) => upgraded ? Upgraded : Base;
    public static implicit operator Num(int value) => new(value, value);
}

public enum SpecKind { Attack, Skill, Power }
/// <summary>「型の版」の4つの型: 拳、掌、脚、歩。</summary>
public enum Kata { Fist, Palm, Kick, Step }
/// <summary>AncientとTokenは「兄妹の版」だけで使う。どちらも報酬には出ない。</summary>
public enum SpecRarity { Basic, Common, Uncommon, Rare, Ancient, Token }

/// <summary>
/// カード1枚の定義。数値と効果をここに1度だけ書き、MODとシミュレーターの両方で同じものを使う。
/// </summary>
public sealed record CardSpec(
    string Name,
    DragonType Type,
    SpecKind Kind,
    SpecRarity Rarity,
    int Cost,
    IReadOnlyDictionary<string, Num> Vars,
    Func<ICardContext, Task> Play)
{
    // コストと数値は、カード調整ツール(src/TwinDragonsMod/TwinDragonsModCode/Editor)が後から入れ替える
    public int Cost { get; set; } = Cost;
    public IReadOnlyDictionary<string, Num> Vars { get; set; } = Vars;
    /// <summary>紫龍の気コスト。使う時に払う。</summary>
    public int RedCost { get; init; }
    public int BlueCost { get; init; }
    public bool Retain { get; init; }
    public bool Exhaust { get; init; }
    /// <summary>アタックが敵全体に当たる。</summary>
    public bool TargetsAll { get; init; }
    /// <summary>強化でコストが変わる量。</summary>
    public int UpgradeCostBy { get; set; }
    /// <summary>このカードが付けるパワー。</summary>
    public PowerSpec? Power { get; init; }

    /// <summary>条件が満たされていて、手札で光らせたい時にtrue。</summary>
    public Func<ICardState, bool>? IsPrimed { get; init; }

    /// <summary>「型の版」(tools/Simulator/KataCards.cs)だけで使う。今の気の版ではnull。</summary>
    public Kata? Kata { get; init; }
    /// <summary>「型の版」だけで使う。自分の型を持たず、最後に使ったカードの型になる。</summary>
    public bool InheritsKata { get; init; }
    /// <summary>「型の版」だけで使う。使うと必ず交差する。</summary>
    public bool AlwaysCrosses { get; init; }
    /// <summary>「兄妹の版」だけで使う。効果の後に、前に立つ方が交代する。</summary>
    public bool HandsOver { get; init; }
    /// <summary>ここから5つは「兄妹の版」だけで使う。残りのエナジーをすべて払う(コストX)。</summary>
    public bool CostsAll { get; init; }
    /// <summary>このターンに交代した回数だけ、コストが下がる。</summary>
    public bool CheaperPerSwitch { get; init; }
    /// <summary>ため1つごとに、コストが下がる。</summary>
    public bool CheaperPerCharge { get; init; }
    /// <summary>このカードでの交代では、下がる方だけでなく二人ともためを放つ。</summary>
    public bool ReleasesBoth { get; init; }
    /// <summary>使う時に敵1体を選ぶか。TargetsAllなら選ばずに敵全体になる。</summary>
    public bool AimsAtEnemy { get; init; } = Kind == SpecKind.Attack || Vars.ContainsKey(V.Doom);
    /// <summary>使う時に、他の味方を1人選ぶ。</summary>
    public bool AimsAtAlly { get; init; }
    /// <summary>協力プレイの時だけ報酬に出る。</summary>
    public bool MultiplayerOnly { get; init; }
    /// <summary>「型の版」と「兄妹の版」だけで使う。今使うと上乗せされる量。</summary>
    public Func<ICardState, int>? Extra { get; init; }
}

/// <summary>Varsで使う名前。ローカライズの {Damage:diff()} などと対応する。</summary>
public static class V
{
    public const string Damage = "Damage";
    public const string Block = "Block";
    public const string Hits = "Hits";
    /// <summary>発勁に必要な気の数。</summary>
    public const string Hakkei = "Hakkei";
    /// <summary>発勁や条件達成で増える量。</summary>
    public const string Bonus = "Bonus";
    public const string PerKi = "PerKi";
    /// <summary>この戦闘で交差した回数ごとに増えるダメージ。</summary>
    public const string PerCross = "PerCross";
    /// <summary>この戦闘で使った紫龍のカード1枚ごとに増えるダメージ。</summary>
    public const string PerPurple = "PerPurple";
    public const string RedKi = "RedKi";
    public const string BlueKi = "BlueKi";
    public const string Energy = "Energy";
    /// <summary>保留するたびに増えるダメージ。</summary>
    public const string RetainGrowth = "RetainGrowth";
    /// <summary>保留するたびに減るコスト。</summary>
    public const string RetainDiscount = "RetainDiscount";
    public const string Draw = "Cards";
    public const string Force = "Force";
    /// <summary>弱体。受けるアタックのダメージが1.5倍になるターン数。</summary>
    public const string Vulnerable = "Vulnerable";
    /// <summary>脱力。与えるアタックのダメージが0.75倍になるターン数。</summary>
    public const string Weak = "Weak";
    /// <summary>ここから4つは「型の版」だけで使う。型1種類ごと、同じ型1枚ごと、このターンの交差1回ごとに増える量と、必要な型の種類。</summary>
    public const string PerKind = "PerKind";
    public const string PerSame = "PerSame";
    public const string PerTurnCross = "PerTurnCross";
    public const string Kinds = "Kinds";
    /// <summary>デッキの中身1つごとに増える量。</summary>
    public const string PerDeck = "PerDeck";
    /// <summary>ここから2つは「兄妹の版」だけで使う。ため1つごとに増える量と、妹の一撃が増える量。</summary>
    public const string PerCharge = "PerCharge";
    /// <summary>「兄妹の版」だけで使う。手札のカード1枚ごとに増える量。</summary>
    public const string PerHand = "PerHand";
    /// <summary>「兄妹の版」だけで使う。得るための数。</summary>
    public const string Charge = "Charge";
    public const string Blow = "Blow";
    public const string HpLoss = "HpLoss";
    /// <summary>「兄妹の版」だけで使う。与える破滅の量。敵のターンの終わりに、敵のHPが破滅以下なら倒れる。</summary>
    public const string Doom = "Doom";
    /// <summary>「兄妹の版」だけで使う。自分に与える破滅の量と、減らす量。自分のターンの終わりに、HPが破滅以下なら倒れる。</summary>
    public const string SelfDoom = "SelfDoom";
    public const string Calm = "Calm";
    /// <summary>付けるパワーの量。</summary>
    public const string Power = "Power";
}

/// <summary>「型の版」だけで使う。戦闘を始めた時のデッキの中身を数えたもの。戦闘中は変わらない。</summary>
/// <param name="MostKata">一番多い型のカードの枚数。型を引き継ぐカードは数えない。</param>
/// <param name="Names">名前の違うカードの種類。</param>
/// <param name="Pairs">赤龍と青龍のカードの、少ない方の枚数。</param>
/// <param name="Reds">赤龍のカードの枚数。</param>
public readonly record struct DeckCounts(int MostKata, int Names, int Pairs, int Reds);

/// <summary>見るだけの戦闘状態。</summary>
public interface ICardState
{
    /// <summary>強化や戦闘中の変化を反映した、カードの現在の数値。</summary>
    int this[string var] { get; }
    /// <summary>「気の版」だけで使う。</summary>
    int Ki(KiColor color) => 0;
    int CrossingsThisTurn { get; }
    int CrossingsThisCombat { get; }
    /// <summary>この戦闘で使った他の紫龍のカードの枚数。今使っているカードは数えない。</summary>
    int OtherPurplesThisCombat => 0;
    /// <summary>このターンに使った他のアタックの枚数。今使っているカードは数えない。</summary>
    int OtherAttacksThisTurn => 0;
    /// <summary>「型の版」だけで使う。このターンに使った、同じ型の他のカードの枚数。</summary>
    int SameKataThisTurn => 0;
    /// <summary>「型の版」だけで使う。このターンに使った型の種類。今使っているカードの型も数える。</summary>
    int KataKindsThisTurn => 0;
    /// <summary>「型の版」と「兄妹の版」だけで使う。</summary>
    DeckCounts Deck => default;
    /// <summary>「兄妹の版」だけで使う。ための数。今のカードでたまる分も数える。</summary>
    int Charge => 0;
    /// <summary>ここから4つも「兄妹の版」だけで使う。コストXで払ったエナジー、手札の他のカードの枚数、そのうちその色の枚数、敵がこのターン攻撃してくるか。</summary>
    int EnergySpent => 0;
    int OtherCardsInHand => 0;
    int OtherCardsInHandOf(DragonType type) => 0;
    bool EnemyWillAttack => false;
    /// <summary>このターンに使った他のカードの枚数。</summary>
    int OtherCardsThisTurn => 0;
    int EnemyDoom => 0;
    int EnemyHp => 0;
    /// <summary>自分に付いている破滅。</summary>
    int OwnDoom => 0;
    int Block => 0;
    /// <summary>「兄妹の版」だけで使う。付いているパワーの量。</summary>
    int AmountOf(PowerSpec power) => 0;
}

/// <summary>カードとパワーのどちらからも呼べる操作。MODではゲーム本体、シミュレーターでは簡易戦闘が実行する。</summary>
public interface IEffects
{
    int CrossingsThisTurn { get; }
    /// <summary>「気の版」だけで使う。</summary>
    int AttacksThisTurn => 0;
    Task GainBlock(int amount);
    Task GainKi(KiColor color, int amount) => throw new NotSupportedException();
    Task GainEnergy(int amount);
    Task GainPower(PowerSpec power, int amount);
    Task Draw(int amount);
    /// <summary>「兄妹の版」だけで使う。自分に破滅を与える。</summary>
    Task DoomSelf(int amount) => throw new NotSupportedException();
    /// <summary>味方全員にパワーを付ける。1人の時は自分だけ。</summary>
    Task GiveEveryone(PowerSpec power, int amount) => GainPower(power, amount);
}

/// <summary>カードの効果から呼べる操作。</summary>
public interface ICardContext : ICardState, IEffects
{
    new int CrossingsThisTurn { get; }
    Task Attack(int damage, int hits = 1);
    /// <summary>気がamount以上ある時だけ消費する。足りなければ何も減らさずfalse。</summary>
    Task<bool> TrySpendKi(KiColor color, int amount) => throw new NotSupportedException();
    Task LoseHp(int amount) => throw new NotSupportedException();
    /// <summary>このカードの対象に付ける。</summary>
    Task ApplyVulnerable(int amount);
    Task ApplyWeak(int amount);
    /// <summary>「型の版」だけで使う。その名前のカードを1枚、山札から手札に加える。</summary>
    Task FetchFromDraw(string name) => throw new NotSupportedException();
    /// <summary>ここから下は「兄妹の版」だけで使う。</summary>
    Task GainCharge(int amount) => throw new NotSupportedException();
    Task LoseCharge() => throw new NotSupportedException();
    Task AddToHand(CardSpec card, int count) => throw new NotSupportedException();
    Task LoseOwnDoom(int amount) => throw new NotSupportedException();
    /// <summary>HPが破滅以下の敵を、その場で倒す。</summary>
    Task FinishDoomed() => throw new NotSupportedException();
    /// <summary>手札をすべて捨てる。</summary>
    Task DiscardHand() => throw new NotSupportedException();
    /// <summary>このカードの対象に付ける。TargetsAllなら敵全体。</summary>
    Task ApplyDoom(int amount) => throw new NotSupportedException();
    /// <summary>点穴。このカードの対象に、後で破滅になる印を付ける。敵が1体だけのシミュレーターでは、自分のパワーとして数える。</summary>
    Task DoomLater(PowerSpec countdown, int amount) => GainPower(countdown, amount);
    /// <summary>ここから3つは協力プレイ用。選んだ味方がブロックを得る。味方全員がエナジーを得る、カードを引く。</summary>
    Task BlockAlly(int amount) => Task.CompletedTask;
    Task EnergizeEveryone(int amount) => GainEnergy(amount);
    Task EveryoneDraws(int amount) => Draw(amount);
}

public static class CardContextExtensions
{
    public static async Task<int> SpendAllKi(this ICardContext c, KiColor color)
    {
        var amount = c.Ki(color);
        if (amount > 0) await c.TrySpendKi(color, amount);
        return amount;
    }

    /// <summary>発勁。カードと同じ色の気が足りれば消費してtrue。</summary>
    public static Task<bool> Hakkei(this ICardContext c, KiColor color) => c.TrySpendKi(color, c[V.Hakkei]);

    public static async Task Harmony(this ICardContext c)
    {
        var (red, blue) = KiRules.Harmony(c.Ki(KiColor.Red), c.Ki(KiColor.Blue));
        if (red > 0) await c.GainKi(KiColor.Red, red);
        if (blue > 0) await c.GainKi(KiColor.Blue, blue);
    }
}

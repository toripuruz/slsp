using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>比べるための、カード一式。Duoは今のMODと同じ「兄妹の版」。Kiの「気の版」とKataの「型の版」は、前に試したもの。</summary>
public sealed record CardSet(
    string Name,
    IReadOnlyList<CardSpec> All,
    IReadOnlyList<CardSpec> StartingDeck,
    (string Name, CardSpec[] Added)[] Decks)
{
    public int StartKi { get; init; }
    /// <summary>戦闘の始めから付いている、レリックの代わりのパワー。</summary>
    public SimPower[] Relic { get; init; } = [];
    /// <summary>構え。最後に使ったカードの型と色が次のターンに残る。</summary>
    public bool KeepsStance { get; init; }
    /// <summary>兄妹のどちらかが前に立つ。</summary>
    public bool HasFront { get; init; }
    /// <summary>カードを使った時に直接付くパワー以外で、戦闘中に現れるもの。</summary>
    public PowerSpec[] OtherPowers { get; init; } = [];

    public CardSpec[] Rewards => [.. All.Where(s => s.Rarity is SpecRarity.Common or SpecRarity.Uncommon or SpecRarity.Rare && !s.MultiplayerOnly)];
    public PowerSpec[] Powers => [.. OtherPowers, .. All.Where(c => c.Power != null).Select(c => c.Power!)];

    public Battle NewBattle(EnemyPlan enemy, IEnumerable<SimCard> deck, int hp, int seed, bool hidesDraws = false) =>
        new(enemy, deck, hp, StartKi, seed, hidesDraws, Relic, KeepsStance, HasFront);

    public static readonly CardSet Ki = new("気の版", Balance.All, Balance.StartingDeck, Scenarios.Decks)
    {
        StartKi = Balance.PendantKi,
        OtherPowers = [Balance.CoiledForce, Balance.RisingViolet],
    };

    public static readonly CardSet Kata = new("型の版", KataCards.All, KataCards.StartingDeck, KataCards.Decks)
    {
        Relic = [new SimPower(KataCards.Pendant, KataCards.PendantBlock)],
        KeepsStance = true,
        OtherPowers = [KataCards.Pendant, .. KataCards.Mastery],
    };

    public static readonly CardSet Duo = new("兄妹の版", DuoCards.All, DuoCards.StartingDeck, DuoCards.Decks)
    {
        Relic = [new SimPower(DuoCards.SisterBlow, DuoCards.StartBlow), new SimPower(DuoCards.BrotherGuard, DuoCards.StartGuard)],
        KeepsStance = true,
        HasFront = true,
        OtherPowers = [DuoCards.SisterBlow, DuoCards.BrotherGuard, DuoCards.Vigor, DuoCards.Strength, DuoCards.NextEnergy, DuoCards.StillBlock, DuoCards.Encore, DuoCards.Lingering, DuoCards.Point3, DuoCards.Point2, DuoCards.Point1],
    };

    public static readonly CardSet[] Every = [Duo, Kata, Ki];
    public static CardSet Named(string name) => Every.FirstOrDefault(s => s.Name == name) ?? Duo;

    /// <summary>コマンドラインのAIが使う版。AIの部品を使い始めた後は変えない。</summary>
    public static CardSet Current { get; set; } = Ki;
}

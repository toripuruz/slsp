using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>比べるための、カード一式。Kiは今のMODと同じ「気の版」、Kataは試作中の「型の版」。</summary>
public sealed record CardSet(
    string Name,
    IReadOnlyList<CardSpec> All,
    IReadOnlyList<CardSpec> StartingDeck,
    (string Name, CardSpec[] Added)[] Decks)
{
    public int StartKi { get; init; }
    /// <summary>戦闘の始めから付いている、レリックの代わりのパワー。</summary>
    public SimPower? Relic { get; init; }
    /// <summary>構え。最後に使ったカードの型と色が次のターンに残る。</summary>
    public bool KeepsStance { get; init; }
    /// <summary>カードを使った時に直接付くパワー以外で、戦闘中に現れるもの。</summary>
    public PowerSpec[] OtherPowers { get; init; } = [];

    public CardSpec[] Rewards => [.. All.Where(s => s.Rarity != SpecRarity.Basic)];
    public PowerSpec[] Powers => [.. OtherPowers, .. All.Where(c => c.Power != null).Select(c => c.Power!)];

    public Battle NewBattle(EnemyPlan enemy, IEnumerable<SimCard> deck, int hp, int seed, bool hidesDraws = false) =>
        new(enemy, deck, hp, StartKi, seed, hidesDraws, Relic, KeepsStance);

    public static readonly CardSet Ki = new("気の版", Balance.All, Balance.StartingDeck, Scenarios.Decks)
    {
        StartKi = Balance.PendantKi,
        OtherPowers = [Balance.CoiledForce, Balance.RisingViolet],
    };

    public static readonly CardSet Kata = new("型の版", KataCards.All, KataCards.StartingDeck, KataCards.Decks)
    {
        Relic = new SimPower(KataCards.Pendant, KataCards.PendantBlock),
        KeepsStance = true,
        OtherPowers = [KataCards.Pendant, .. KataCards.Mastery],
    };

    /// <summary>コマンドラインのAIが使う版。AIの部品を使い始めた後は変えない。</summary>
    public static CardSet Current { get; set; } = Ki;
}

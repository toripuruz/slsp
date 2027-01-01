using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Duo;
using TwinDragonsMod.TwinDragonsModCode.Powers;

namespace TwinDragonsMod.TwinDragonsModCode.Cards;

/// <summary>
/// カードから見た戦闘の様子。使い始めるまで(playing = false)は、使えば先に起きる交代とためを数に入れて、
/// 手札にあるうちから使った時と同じ数を見せる。
/// </summary>
internal class GameCardState(DragonCard card, Creature? target, bool playing = false) : ICardState
{
    protected DragonCard Card { get; } = card;
    protected Creature? Target { get; } = target;
    protected Player Owner => Card.Owner;
    protected ICombatState Combat => Card.CombatState!;

    private int Upcoming => !playing && DuoActions.WouldSwitch(Card) ? 1 : 0;

    public int this[string var] => Card.DynamicVars[var].IntValue;
    public int CrossingsThisTurn => DuoActions.SwitchesThisTurn(Owner) + Upcoming;
    public int CrossingsThisCombat => DuoActions.SwitchesThisCombat(Owner) + Upcoming;

    public int Charge => playing ? DuoActions.Charge(Owner)
        : Upcoming > 0 ? 0
        : DuoActions.Charge(Owner) + (DuoActions.TypeOf(Card) == DuoActions.Front(Owner) ? 1 : 0);

    public int EnergySpent => Card.Spec.CostsAll ? Card.ResolveEnergyXValue() : 0;

    private IEnumerable<CardModel> OtherHand =>
        CardPile.GetCards(Owner, PileType.Hand).Where(c => c != Card);

    public int OtherCardsInHand => OtherHand.Count();
    public int OtherCardsInHandOf(DragonType type) => OtherHand.Count(c => DuoActions.TypeOf(c) == type);

    /// <summary>このターンに使った他のカード。効果が2回出るカードも1枚と数える。</summary>
    public int OtherCardsThisTurn => Math.Max(0, CombatManager.Instance.History.CardPlaysStarted.Count(e =>
        e.CardPlay.Player == Owner && e.CardPlay.IsFirstInSeries && e.HappenedThisTurn(Combat)) - (playing ? 1 : 0));

    public bool EnemyWillAttack => Target?.Monster?.IntendsToAttack == true;
    public int EnemyDoom => Target?.GetPowerAmount<DoomPower>() ?? 0;
    public int EnemyHp => Target?.CurrentHp ?? 0;
    public int OwnDoom => Owner.Creature.GetPowerAmount<DoomPower>();
    public int Block => Owner.Creature.Block;
    public int AmountOf(PowerSpec power) => DragonPowers.AmountOn(Owner.Creature, power);

    /// <summary>戦闘中の増減は含めない、デッキの中身。</summary>
    public DeckCounts Deck
    {
        get
        {
            var deck = Owner.Deck.Cards;
            var reds = deck.Count(c => c is DragonCard { Spec.Type: DragonType.Red });
            var blues = deck.Count(c => c is DragonCard { Spec.Type: DragonType.Blue });
            return new DeckCounts(0, deck.Select(c => c.Id).Distinct().Count(), Math.Min(reds, blues), reds);
        }
    }
}

/// <summary>カードの効果をゲーム本体の命令に置き換える。</summary>
internal sealed class GameCardContext(DragonCard card, PlayerChoiceContext choice, CardPlay play)
    : GameCardState(card, play.Target, playing: true), ICardContext
{
    private Creature Self => Owner.Creature;

    /// <summary>効果の先に出る妹の一撃で、対象がもう倒れていることがある。</summary>
    private Creature[] Targets => Card.Spec.TargetsAll ? [.. Combat.HittableEnemies]
        : Target is { IsEnemy: true, IsHittable: true } ? [Target] : [];

    public async Task Attack(int damage, int hits = 1)
    {
        if (hits <= 0 || Targets.Length == 0) return;
        var attack = DamageCmd.Attack(damage).FromCard(Card, play);
        attack = Card.Spec.TargetsAll ? attack.TargetingAllOpponents(Combat) : attack.Targeting(Target!);
        await attack
            .WithHitCount(hits)
            .WithHitFx(hits == 1 ? "vfx/vfx_heavy_blunt" : "vfx/vfx_attack_blunt")
            .Execute(choice);
    }

    public async Task GainBlock(int amount) => await CreatureCmd.GainBlock(Self, amount, ValueProp.Move, play);
    public Task GainEnergy(int amount) => PlayerCmd.GainEnergy(amount, Owner);
    public Task Draw(int amount) => amount > 0 ? CardPileCmd.Draw(choice, amount, Owner) : Task.CompletedTask;
    public Task GainPower(PowerSpec power, int amount) => DragonPowers.Apply(power, choice, Self, amount, Self, Card);

    public Task ApplyVulnerable(int amount) => ApplyToTargets<VulnerablePower>(amount);
    public Task ApplyWeak(int amount) => ApplyToTargets<WeakPower>(amount);
    public Task ApplyDoom(int amount) => ApplyToTargets<DoomPower>(amount);
    public Task DoomLater(PowerSpec countdown, int amount) => ApplyToTargets<DuoPressurePointPower>(amount);

    private async Task ApplyToTargets<T>(int amount) where T : PowerModel
    {
        if (amount <= 0) return;
        foreach (var target in Targets)
            await PowerCmd.Apply<T>(choice, target, amount, Self, Card);
    }

    public Task GainCharge(int amount)
    {
        DuoActions.GainCharge(Owner, amount);
        return Task.CompletedTask;
    }

    public Task LoseCharge()
    {
        DuoActions.LoseCharge(Owner);
        return Task.CompletedTask;
    }

    public Task DoomSelf(int amount) => DuoActions.DoomSelf(choice, Owner, amount, Card);

    public async Task LoseOwnDoom(int amount)
    {
        var lost = Math.Min(amount, OwnDoom);
        if (lost > 0 && Self.GetPower<DoomPower>() is { } doom)
            await PowerCmd.ModifyAmount(choice, doom, -lost, Self, Card);
    }

    public Task FinishDoomed() => DoomPower.DoomKill(DoomPower.GetDoomedCreatures(Combat.HittableEnemies));

    public Task DiscardHand() => CardCmd.Discard(choice, OtherHandNow());
    private CardModel[] OtherHandNow() => [.. CardPile.GetCards(Owner, PileType.Hand).Where(c => c != Card)];

    public async Task AddToHand(CardSpec card, int count)
    {
        if (card != DuoCards.ShadowFist) throw new NotSupportedException(card.Name);
        var made = Enumerable.Range(0, count).Select(_ => Combat.CreateCard<DuoShadowFist>(Owner)).ToArray();
        if (Card.IsUpgraded) CardCmd.Upgrade(made, CardPreviewStyle.None);
        await CardPileCmd.AddGeneratedCardsToCombat(made, PileType.Hand, Owner);
    }

    public async Task FetchFromDraw(string name)
    {
        if (CardPile.GetCards(Owner, PileType.Hand).Count() >= CardPile.MaxCardsInHand) return;
        var found = CardPile.GetCards(Owner, PileType.Draw).FirstOrDefault(c => c is DragonCard dragon && dragon.Spec.Name == name);
        if (found != null) await CardPileCmd.Add(found, PileType.Hand);
    }

    // ---- 協力プレイ用 ----

    private Player[] Everyone => [.. Combat.Players.Where(p => p.Creature.IsAlive)];

    public async Task GiveEveryone(PowerSpec power, int amount)
    {
        foreach (var player in Everyone)
            await DragonPowers.Apply(power, choice, player.Creature, amount, Self, Card);
    }

    public async Task BlockAlly(int amount)
    {
        if (Target is { IsPlayer: true, IsAlive: true }) await CreatureCmd.GainBlock(Target, amount, ValueProp.Move, play);
    }

    public async Task EnergizeEveryone(int amount)
    {
        foreach (var player in Everyone) await PlayerCmd.GainEnergy(amount, player);
    }

    public async Task EveryoneDraws(int amount)
    {
        foreach (var player in Everyone)
            await CardPileCmd.DrawWithoutBlockingOnOtherPlayers(choice, amount, player, Card);
    }
}

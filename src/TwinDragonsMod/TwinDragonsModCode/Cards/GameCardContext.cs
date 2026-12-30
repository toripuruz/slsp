using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Ki;

namespace TwinDragonsMod.TwinDragonsModCode.Cards;

internal class GameCardState(DragonCard card) : ICardState
{
    protected DragonCard Card { get; } = card;

    public int this[string var] => Card.DynamicVars[var].IntValue;
    public int Ki(KiColor color) => KiActions.Amount(Card.Owner, color);
    public int CrossingsThisTurn => KiActions.CrossingsThisTurn(Card.Owner);
}

/// <summary>カードの効果をゲーム本体の命令に置き換える。</summary>
internal sealed class GameCardContext(DragonCard card, PlayerChoiceContext choice, CardPlay play)
    : GameCardState(card), ICardContext
{
    public async Task Attack(int damage, int hits = 1)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(damage)
            .FromCard(Card, play)
            .Targeting(play.Target)
            .WithHitCount(hits)
            .WithHitFx(hits == 1 ? "vfx/vfx_heavy_blunt" : "vfx/vfx_attack_blunt")
            .Execute(choice);
    }

    public async Task GainBlock(int amount) =>
        await CreatureCmd.GainBlock(Card.Owner.Creature, amount, ValueProp.Move, play);

    public Task GainKi(KiColor color, int amount)
    {
        KiActions.Gain(Card.Owner, color, amount);
        return Task.CompletedTask;
    }

    public Task<bool> TrySpendKi(KiColor color, int amount) =>
        KiActions.TrySpend(Card.Owner, color, amount, Card);

    public Task GainEnergy(int amount) => PlayerCmd.GainEnergy(amount, Card.Owner);
}

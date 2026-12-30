using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Extensions;
using TwinDragonsMod.TwinDragonsModCode.Ki;

namespace TwinDragonsMod.TwinDragonsModCode.Powers;

/// <summary>双龍のパワーの土台。効果は <see cref="Balance"/> の PowerSpec から読む。</summary>
public abstract class DragonPower(PowerSpec spec) : CustomPowerModel
{
    private int _amountBeforeCard;
    private int _counter;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PowerImagePath();
    public override string CustomBigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigPowerImagePath();

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        spec.DamageBonus != null && dealer == Owner && cardSource != null && props.IsPoweredAttack()
            ? spec.DamageBonus(Amount, Describe(cardSource, crossed: false))
            : 0;

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        // このパワーを付けたカード自身には反応しないよう、使う前の量を覚えておく
        if (cardPlay.Player.Creature == Owner) _amountBeforeCard = Amount;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (spec.AfterCard == null || _amountBeforeCard <= 0 || cardPlay.Player.Creature != Owner) return;
        await spec.AfterCard(new Context(this, choiceContext, _amountBeforeCard),
            Describe(cardPlay.Card, KiActions.DidCross(cardPlay)));
    }

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (spec.AfterHit == null || dealer != Owner || target == Owner
            || cardSource?.Type != CardType.Attack || !props.IsPoweredAttack()) return;
        await spec.AfterHit(new Context(this, choiceContext, Amount));
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (spec.TurnEnd == null || side != Owner.Side) return;
        await spec.TurnEnd(new Context(this, choiceContext, Amount));
    }

    private static PlayedCard Describe(CardModel card, bool crossed) => new(
        (card as DragonCard)?.Spec.Type ?? DragonType.Neutral, card.Type == CardType.Attack, card.EnergyCost.Canonical, crossed);

    private sealed class Context(DragonPower power, PlayerChoiceContext choice, int amount) : IPowerContext
    {
        private Player Player => power.Owner.Player!;

        public int Amount => amount;
        public int Counter { get => power._counter; set => power._counter = value; }
        public int CrossingsThisTurn => KiActions.CrossingsThisTurn(Player);
        public int AttacksThisTurn => KiActions.AttacksThisTurn(Player);

        public async Task GainBlock(int value)
        {
            power.Flash();
            await CreatureCmd.GainBlock(power.Owner, value, ValueProp.Unpowered, null);
        }

        public Task GainKi(KiColor color, int value)
        {
            KiActions.Gain(Player, color, value);
            return Task.CompletedTask;
        }

        public Task GainEnergy(int value) => PlayerCmd.GainEnergy(value, Player);
        public Task Draw(int value) => CardPileCmd.Draw(choice, value, Player);
        public Task GainPower(PowerSpec gained, int value) =>
            DragonPowers.Apply(gained, choice, power.Owner, value, null);

        public async Task Lose(int value) => await PowerCmd.ModifyAmount(choice, power, -value, power.Owner, null);

        public async Task DamageAllEnemies(int value)
        {
            power.Flash();
            await CreatureCmd.Damage(choice, power.CombatState.HittableEnemies, value, ValueProp.Unpowered, power.Owner);
        }
    }
}

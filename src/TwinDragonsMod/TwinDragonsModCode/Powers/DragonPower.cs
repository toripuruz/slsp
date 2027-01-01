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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Duo;
using TwinDragonsMod.TwinDragonsModCode.Extensions;

namespace TwinDragonsMod.TwinDragonsModCode.Powers;

/// <summary>双龍のパワーの土台。効果は <see cref="DuoCards"/> の PowerSpec から読む。</summary>
public abstract class DragonPower(PowerSpec spec) : CustomPowerModel
{
    private int _amountBeforeCard;
    private int _counter;

    public PowerSpec Spec => spec;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => spec.HasNoAmount ? PowerStackType.Single : PowerStackType.Counter;
    public override int DisplayAmount => spec.ShowsCounter ? _counter : Amount;
    public override string CustomPackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PowerImagePath();
    public override string CustomBigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigPowerImagePath();

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        // このパワーを付けたカード自身には反応しないよう、使う前の量を覚えておく。効果が2回出るカードも1枚と数える
        if (cardPlay.Player.Creature == Owner && cardPlay.IsFirstInSeries) _amountBeforeCard = Amount;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (spec.AfterCard == null || cardPlay.Player.Creature != Owner || !cardPlay.IsLastInSeries) return;
        var amount = _amountBeforeCard;
        if (amount <= 0) return;
        var card = cardPlay.Card;
        var charged = card is Cards.DragonCard && DuoActions.State(cardPlay.Player)?.LastCardCharged == true;
        await spec.AfterCard(new Context(this, choiceContext, amount),
            new PlayedCard(DuoActions.TypeOf(card), card.Type == CardType.Attack, card.EnergyCost.Canonical, false) { Charged = charged });
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (spec.TurnStart != null && player.Creature == Owner)
            await spec.TurnStart(new Context(this, choiceContext, Amount));
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (spec.TurnEnd != null && side == Owner.Side)
            await spec.TurnEnd(new Context(this, choiceContext, Amount));
    }

    public override async Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    {
        if (spec.AfterBlock != null && creature == Owner && amount > 0)
            await spec.AfterBlock(new Context(this, new ThrowingPlayerChoiceContext(), Amount));
    }

    internal async Task SwitchOut(PlayerChoiceContext choice)
    {
        if (spec.SwitchOut != null) await spec.SwitchOut(new Context(this, choice, Amount));
    }

    internal async Task OwnDoomed(PlayerChoiceContext choice)
    {
        if (spec.AfterOwnDoom != null) await spec.AfterOwnDoom(new Context(this, choice, Amount));
    }

    private sealed class Context(DragonPower power, PlayerChoiceContext choice, int amount) : IPowerContext
    {
        private Player Player => power.Owner.Player!;
        private ICombatState Combat => power.CombatState;
        private DuoState? State => DuoActions.State(Player);

        public int Amount => amount;
        public int Counter
        {
            get => power._counter;
            set
            {
                power._counter = value;
                power.InvokeDisplayAmountChanged();
            }
        }

        public DragonType? Front => DuoActions.Front(Player);
        public int Charge => DuoActions.Charge(Player);
        public int CrossingsThisTurn => DuoActions.SwitchesThisTurn(Player);
        public bool ReleasesBoth => State?.ReleasesBoth == true;
        public bool Has(PowerSpec spec) => power.Owner.Powers.OfType<DragonPower>().Any(p => p.Spec == spec);

        public Task Switch() => DuoActions.Switch(choice, Player);

        public Task GainCharge(int value)
        {
            DuoActions.GainCharge(Player, value);
            return Task.CompletedTask;
        }

        public async Task GainBlock(int value)
        {
            power.Flash();
            await CreatureCmd.GainBlock(power.Owner, value, ValueProp.Unpowered, null);
        }

        public Task GainEnergy(int value) => PlayerCmd.GainEnergy(value, Player);
        public Task Draw(int value) => CardPileCmd.Draw(choice, value, Player);
        public Task DoomSelf(int value) => DuoActions.DoomSelf(choice, Player, value, null);
        public Task GainPower(PowerSpec gained, int value) =>
            DragonPowers.Apply(gained, choice, power.Owner, value, power.Owner, null);

        public async Task GiveEveryone(PowerSpec given, int value)
        {
            foreach (var ally in Combat.PlayerCreatures.Where(c => c.IsAlive).ToArray())
                await DragonPowers.Apply(given, choice, ally, value, power.Owner, null);
        }

        public async Task Lose(int value) => await PowerCmd.ModifyAmount(choice, power, -value, power.Owner, null);

        public async Task DoomAllEnemies(int value)
        {
            power.Flash();
            await PowerCmd.Apply<DoomPower>(choice, Combat.HittableEnemies.ToArray(), value, power.Owner, null);
        }

        public async Task DamageAllEnemies(int value)
        {
            power.Flash();
            await CreatureCmd.Damage(choice, Combat.HittableEnemies.ToArray(), value, ValueProp.Unpowered, power.Owner);
        }

        public async Task DamageEnemy(int value)
        {
            var target = State?.SwitchTarget;
            if (target is not { IsEnemy: true, IsHittable: true })
                target = Combat.HittableEnemies.Count > 0 ? Player.RunState.Rng.CombatTargets.NextItem(Combat.HittableEnemies) : null;
            if (target == null) return;
            power.Flash();
            await CreatureCmd.Damage(choice, target, value, ValueProp.Unpowered, power.Owner);
        }
    }
}

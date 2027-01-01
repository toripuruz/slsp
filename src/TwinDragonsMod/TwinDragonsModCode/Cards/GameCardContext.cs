using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Ki;
using TwinDragonsMod.TwinDragonsModCode.Powers;

namespace TwinDragonsMod.TwinDragonsModCode.Cards;

internal class GameCardState(DragonCard card) : ICardState
{
    protected DragonCard Card { get; } = card;

    public int this[string var] => Card.DynamicVars[var].IntValue;
    public int Ki(KiColor color) => KiActions.Amount(Card.Owner, color);
    public int CrossingsThisTurn => KiActions.CrossingsThisTurn(Card.Owner);
    public int CrossingsThisCombat => KiActions.CrossingsThisCombat(Card.Owner);
    public int OtherPurplesThisCombat => KiActions.PurplesThisCombat(Card.Owner);
    public int OtherAttacksThisTurn => KiActions.AttacksThisTurn(Card.Owner, except: Card);
}

/// <summary>カードの効果をゲーム本体の命令に置き換える。</summary>
internal sealed class GameCardContext(DragonCard card, PlayerChoiceContext choice, CardPlay play)
    : GameCardState(card), ICardContext
{
    public async Task Attack(int damage, int hits = 1)
    {
        var attack = DamageCmd.Attack(damage).FromCard(Card, play);
        if (Card.Spec.TargetsAll)
        {
            attack = attack.TargetingAllOpponents(Card.CombatState!);
        }
        else
        {
            ArgumentNullException.ThrowIfNull(play.Target);
            attack = attack.Targeting(play.Target);
        }
        await attack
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

    public int AttacksThisTurn => KiActions.AttacksThisTurn(Card.Owner);

    public Task Draw(int amount) => CardPileCmd.Draw(choice, amount, Card.Owner);

    public Task ApplyVulnerable(int amount) => ApplyToTargets<VulnerablePower>(amount);
    public Task ApplyWeak(int amount) => ApplyToTargets<WeakPower>(amount);

    private async Task ApplyToTargets<T>(int amount) where T : PowerModel
    {
        IEnumerable<Creature> targets = Card.Spec.TargetsAll ? Card.CombatState!.HittableEnemies : [play.Target!];
        foreach (var target in targets.ToArray())
            await PowerCmd.Apply<T>(choice, target, amount, Card.Owner.Creature, Card);
    }

    public async Task LoseHp(int amount) =>
        await CreatureCmd.Damage(choice, Card.Owner.Creature, amount, DamageProps.cardHpLoss, Card, play);

    public Task GainPower(PowerSpec power, int amount) =>
        DragonPowers.Apply(power, choice, Card.Owner.Creature, amount, Card);

    public Task GainEnergy(int amount) => PlayerCmd.GainEnergy(amount, Card.Owner);
}

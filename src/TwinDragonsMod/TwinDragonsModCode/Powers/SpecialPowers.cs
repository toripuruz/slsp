using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BaseLib.Abstracts;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Duo;
using TwinDragonsMod.TwinDragonsModCode.Extensions;

namespace TwinDragonsMod.TwinDragonsModCode.Powers;

/// <summary>先の先。次に使うカードの効果を2回にする。交代とために関わるのは1回だけ。</summary>
public sealed class DuoEncore() : DragonPower(DuoCards.Encore)
{
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner.Creature == Owner ? playCount + 1 : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card) => PowerCmd.Decrement(this);
}

/// <summary>兄妹稽古。色が変わったカードには、赤龍か青龍の言葉も付ける。</summary>
public sealed class DuoSiblingPracticePower() : DragonPower(DuoCards.SiblingPractice.Power!)
{
    public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
    {
        if (card is not DragonCard dragon || card.Owner.Creature != Owner || Spec.Recolors!(dragon.Spec) is not { } type) return false;
        return keywords.Add(type == DragonType.Red ? DragonKeywords.RedDragon : DragonKeywords.BlueDragon);
    }
}

/// <summary>倒れない！ 次の自分のターンまで、HPが1より下がらず、自分の破滅でも倒れない。</summary>
public sealed class DuoGutsPower() : DragonPower(DuoCards.Guts.Power!)
{
    private int _lastHp;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _lastHp = Owner.CurrentHp;
        return Task.CompletedTask;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Owner && creature.CurrentHp > 0) _lastHp = creature.CurrentHp;
        return Task.CompletedTask;
    }

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer,
#if STS2_0111
        CardModel? cardSource)
#else
        CardModel? cardSource, DamagePreviewTiming timing)
#endif
        => target == Owner ? Math.Min(amount, Math.Max(0, target.CurrentHp - 1)) : amount;

    // 破滅はダメージではなく、直接倒しにくる。倒れる前のHPに戻して立たせる
    public override bool ShouldDie(Creature creature) => creature != Owner;

    public override async Task AfterPreventingDeath(Creature creature)
    {
        Flash();
        await CreatureCmd.SetCurrentHp(creature, Math.Max(1, _lastHp));
    }

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature == Owner) await PowerCmd.Remove(this);
    }
}

/// <summary>点穴。敵に付き、使った人のターンの始めごとに1つ進んで、最後に破滅になる。1枚ごとに別々に数える。</summary>
public sealed class DuoPressurePointPower : CustomPowerModel
{
    private const string Turns = "Turns";

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(Turns, 3)];
    public override int DisplayAmount => DynamicVars[Turns].IntValue;
    public override string CustomPackedIconPath => "duo_pressure_point_power.png".PowerImagePath();
    public override string CustomBigIconPath => "duo_pressure_point_power.png".BigPowerImagePath();

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Applier) return;
        DynamicVars[Turns].BaseValue -= 1;
        InvokeDisplayAmountChanged();
        if (DynamicVars[Turns].IntValue > 0) return;
        Flash();
        await PowerCmd.Apply<DoomPower>(choiceContext, Owner, Amount, Applier, null);
        await PowerCmd.Remove(this);
    }
}

using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Duo;

namespace TwinDragonsMod.TwinDragonsModCode.Relics;

// 数値は TwinDragons.Rules/DuoItems.cs にある。

/// <summary>朝稽古の砂袋。戦闘の始めに、ためを得る。</summary>
public sealed class MorningSandbag : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Charge", DuoItems.SandbagCharge)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DragonKeywords.Charge)];

    public override async Task BeforeCombatStart()
    {
        Flash();
        await DuoActions.GainCharge(Owner, DynamicVars["Charge"].IntValue);
    }
}

/// <summary>夜食の粥。戦闘の終わりに自分に破滅があれば、回復する。</summary>
public sealed class MidnightPorridge : DragonRelic
{
    private bool _doomed;

    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(DuoItems.PorridgeHeal)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DoomPower>()];

    // 勝った後の処理では、もうパワーが消えている
    public override Task AfterCombatEnd(CombatRoom room)
    {
        _doomed = Owner.Creature.GetPowerAmount<DoomPower>() > 0;
        return Task.CompletedTask;
    }

    public override async Task AfterCombatVictory(CombatRoom room)
    {
        if (!_doomed || Owner.Creature.IsDead) return;
        _doomed = false;
        Flash();
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
    }
}

/// <summary>袖の暗器。兄が下がるたびに、敵全体に破滅を与える。</summary>
public sealed class SleeveDarts : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<DoomPower>(DuoItems.SleeveDoom)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DoomPower>()];

    internal override async Task AfterSwitch(PlayerChoiceContext choice, DragonType steppedBack)
    {
        if (steppedBack != DragonType.Blue) return;
        Flash();
        await PowerCmd.Apply<DoomPower>(choice, Owner.Creature.CombatState!.HittableEnemies.ToArray(),
            DynamicVars.Doom.BaseValue, Owner.Creature, null);
    }
}

/// <summary>半分この饅頭。交代しても、ためが半分残る。</summary>
public sealed class SharedBun : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DragonKeywords.Charge)];

    internal override int KeepCharge(int charge) => DuoItems.HalfKept(charge);

    internal override Task AfterSwitch(PlayerChoiceContext choice, DragonType steppedBack)
    {
        if (DuoActions.Charge(Owner) > 0) Flash();
        return Task.CompletedTask;
    }
}

/// <summary>逆鱗の欠片。自分に破滅を与えるたびに、敵全体にも同じ量を与える。</summary>
public sealed class ReverseScaleShard : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DoomPower>()];

    internal override async Task AfterOwnDoom(PlayerChoiceContext choice, int amount)
    {
        Flash();
        await PowerCmd.Apply<DoomPower>(choice, Owner.Creature.CombatState!.HittableEnemies.ToArray(), amount, Owner.Creature, null);
    }
}

/// <summary>対の鈴。決まった回数の交代ごとに、敵全体にダメージを与え、ブロックを得る。</summary>
public sealed class PairedBells : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    public override bool ShowCounter => CombatManager.Instance.IsInProgress;
    public override int DisplayAmount => IsMutable ? DuoActions.SwitchesThisCombat(Owner) % DuoItems.BellSwitches : 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Switches", DuoItems.BellSwitches),
        new DamageVar(DuoItems.BellDamage, ValueProp.Unpowered),
        new BlockVar(DuoItems.BellBlock, ValueProp.Unpowered),
    ];

    public override Task BeforeCombatStart() => Show();
    public override Task AfterCombatEnd(CombatRoom room) => Show();

    private Task Show()
    {
        Status = CombatManager.Instance.IsInProgress && DisplayAmount == DuoItems.BellSwitches - 1 ? RelicStatus.Active : RelicStatus.Normal;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    internal override async Task AfterSwitch(PlayerChoiceContext choice, DragonType steppedBack)
    {
        await Show();
        if (!DuoItems.BellRings(DuoActions.SwitchesThisCombat(Owner))) return;
        Flash();
        var self = Owner.Creature;
        await CreatureCmd.Damage(choice, self.CombatState!.HittableEnemies.ToArray(), DynamicVars.Damage, self);
        await CreatureCmd.GainBlock(self, DynamicVars.Block, null);
    }
}

/// <summary>おかわりの椀。各ターンに初めてためが3以上になった時、エナジーを得る。</summary>
public sealed class SecondHelpingBowl : DragonRelic
{
    private int _lastTurn;

    public override RelicRarity Rarity => RelicRarity.Shop;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new EnergyVar(DuoItems.BowlEnergy), new DynamicVar("Charge", DuoItems.BowlCharge)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DragonKeywords.Charge), HoverTipFactory.ForEnergy(this)];

    public override Task BeforeCombatStart()
    {
        _lastTurn = 0;
        return Task.CompletedTask;
    }

    internal override async Task AfterChargeGained(int before, int after)
    {
        var turn = Owner.PlayerCombatState!.TurnNumber;
        if (turn == _lastTurn || !DuoItems.BowlFills(before, after)) return;
        _lastTurn = turn;
        Flash();
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
    }
}

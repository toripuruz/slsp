using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Character;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Duo;
using TwinDragonsMod.TwinDragonsModCode.Extensions;
using TwinDragonsMod.TwinDragonsModCode.Powers;

namespace TwinDragonsMod.TwinDragonsModCode.Potions;

/// <summary>双龍の専用ポーションの土台。数値は TwinDragons.Rules/DuoItems.cs にある。</summary>
[Pool(typeof(TwinDragonsPotionPool))]
public abstract class DragonPotion : CustomPotionModel
{
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    private string ImageName => Id.Entry.RemovePrefix().ToLowerInvariant();
    public override string CustomPackedImagePath => $"{ImageName}.png".PotionImagePath();
    public override string CustomPackedOutlinePath => $"{ImageName}_outline.png".PotionImagePath();
    public override string CustomLargeImagePath => $"{ImageName}.png".PotionImagePath();
}

/// <summary>龍の息吹</summary>
public sealed class DragonsBreath : DragonPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Charge", DuoItems.BreathCharge)];
    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DragonKeywords.Charge)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, new Color("e0603a"));
        await DuoActions.GainCharge(Owner, DynamicVars["Charge"].IntValue);
    }
}

/// <summary>阿吽の霊薬</summary>
public sealed class UnisonElixir : DragonPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<DuoSisterBlow>(), HoverTipFactory.FromPower<DuoBrotherGuard>()];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var self = Owner.Creature;
        NCombatRoom.Instance?.PlaySplashVfx(self, TwinDragonsModCode.Character.TwinDragons.Color);
        await DragonPowers.Apply(DuoCards.UnisonDraught, choiceContext, self, 1, self, null);
    }
}

/// <summary>鎮めの薬。自分の破滅をすべて消し、決まった量と消した分を敵全体に与える。</summary>
public sealed class SoothingMedicine : DragonPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override TargetType TargetType => TargetType.AllEnemies;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<DoomPower>(DuoItems.SootheDoom)];
    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DoomPower>()];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var self = Owner.Creature;
        var own = self.GetPowerAmount<DoomPower>();
        if (own > 0) await PowerCmd.Remove<DoomPower>(self);
        await PowerCmd.Apply<DoomPower>(choiceContext, self.CombatState!.HittableEnemies.ToArray(),
            DynamicVars.Doom.BaseValue + own, self, null);
    }
}

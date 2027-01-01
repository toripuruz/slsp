using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Character;
using TwinDragonsMod.TwinDragonsModCode.Extensions;
using TwinDragonsMod.TwinDragonsModCode.Powers;

namespace TwinDragonsMod.TwinDragonsModCode.Relics;

/// <summary>兄妹が下がる時に放つ、妹の一撃と兄の守りを与えるレリック。</summary>
[Pool(typeof(TwinDragonsRelicPool))]
public abstract class SwitchRelic(int blow, int guard) : CustomRelicModel
{
    private const string Blow = "Blow", Guard = "Guard";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(Blow, blow), new DynamicVar(Guard, guard)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<DuoSisterBlow>(), HoverTipFactory.FromPower<DuoBrotherGuard>()];

    public override async Task BeforeCombatStart()
    {
        Flash();
        var (choice, self) = (new ThrowingPlayerChoiceContext(), Owner.Creature);
        await DragonPowers.Apply(DuoCards.SisterBlow, choice, self, DynamicVars[Blow].IntValue, self, null);
        await DragonPowers.Apply(DuoCards.BrotherGuard, choice, self, DynamicVars[Guard].IntValue, self, null);
    }

    private string ImageName => Id.Entry.RemovePrefix().ToLowerInvariant();
    public override string PackedIconPath => $"{ImageName}.png".RelicImagePath();
    protected override string PackedIconOutlinePath => $"{ImageName}_outline.png".RelicImagePath();
    protected override string BigIconPath => $"{ImageName}.png".BigRelicImagePath();
}

/// <summary>対の龍佩</summary>
public sealed class PairedDragonPendant() : SwitchRelic(DuoCards.StartBlow, DuoCards.StartGuard)
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<TwinDragonPearl>();
}

/// <summary>双龍の宝珠(対の龍佩の強化版)</summary>
public sealed class TwinDragonPearl() : SwitchRelic(DuoCards.PearlBlow, DuoCards.PearlGuard)
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
}

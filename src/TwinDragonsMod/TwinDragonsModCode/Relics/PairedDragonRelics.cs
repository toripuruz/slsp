using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Character;
using TwinDragonsMod.TwinDragonsModCode.Extensions;
using TwinDragonsMod.TwinDragonsModCode.Ki;

namespace TwinDragonsMod.TwinDragonsModCode.Relics;

/// <summary>戦闘開始時に赤の気と青の気を得るレリック。</summary>
[Pool(typeof(TwinDragonsRelicPool))]
public abstract class StartingKiRelic(int ki) : CustomRelicModel
{
    private const string KiVar = "Ki";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(KiVar, ki)];

    public override Task BeforeCombatStart()
    {
        Flash();
        KiActions.Gain(Owner, KiColor.Red, DynamicVars[KiVar].IntValue);
        KiActions.Gain(Owner, KiColor.Blue, DynamicVars[KiVar].IntValue);
        return Task.CompletedTask;
    }

    private string ImageName => Id.Entry.RemovePrefix().ToLowerInvariant();
    public override string PackedIconPath => $"{ImageName}.png".RelicImagePath();
    protected override string PackedIconOutlinePath => $"{ImageName}_outline.png".RelicImagePath();
    protected override string BigIconPath => $"{ImageName}.png".BigRelicImagePath();
}

/// <summary>対の龍佩</summary>
public sealed class PairedDragonPendant() : StartingKiRelic(Balance.PendantKi)
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<TwinDragonPearl>();
}

/// <summary>双龍の宝珠(対の龍佩の強化版)</summary>
public sealed class TwinDragonPearl() : StartingKiRelic(Balance.PearlKi)
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
}

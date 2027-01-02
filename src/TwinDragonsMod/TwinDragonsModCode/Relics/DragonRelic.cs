using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Character;
using TwinDragonsMod.TwinDragonsModCode.Extensions;

namespace TwinDragonsMod.TwinDragonsModCode.Relics;

/// <summary>双龍の専用レリックの土台。交代、ため、自分の破滅に反応する所は <see cref="Duo.DuoActions"/> が呼ぶ。</summary>
[Pool(typeof(TwinDragonsRelicPool))]
public abstract class DragonRelic : CustomRelicModel
{
    /// <summary>交代した後に残すため。</summary>
    internal virtual int KeepCharge(int charge) => 0;

    /// <summary>交代が終わった後。</summary>
    internal virtual Task AfterSwitch(PlayerChoiceContext choice, DragonType steppedBack) => Task.CompletedTask;

    internal virtual Task AfterChargeGained(int before, int after) => Task.CompletedTask;

    internal virtual Task AfterOwnDoom(PlayerChoiceContext choice, int amount) => Task.CompletedTask;

    private string ImageName => Id.Entry.RemovePrefix().ToLowerInvariant();
    public override string PackedIconPath => $"{ImageName}.png".RelicImagePath();
    protected override string PackedIconOutlinePath => $"{ImageName}_outline.png".RelicImagePath();
    protected override string BigIconPath => $"{ImageName}.png".BigRelicImagePath();
}

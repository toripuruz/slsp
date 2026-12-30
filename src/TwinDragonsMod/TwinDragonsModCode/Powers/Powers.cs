using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using TwinDragons.Rules;

namespace TwinDragonsMod.TwinDragonsModCode.Powers;

// 効果は TwinDragons.Rules/Balance.cs にある。
public sealed class CoiledForcePower() : DragonPower(Balance.CoiledForce);
public sealed class MountainStancePower() : DragonPower(Balance.MountainStance.Power!);
public sealed class OneBlowCreedPower() : DragonPower(Balance.OneBlowCreed.Power!);
public sealed class UnyieldingPower() : DragonPower(Balance.Unyielding.Power!);
public sealed class FlowingFormPower() : DragonPower(Balance.FlowingForm.Power!);
public sealed class BlueMasteryPower() : DragonPower(Balance.BlueMastery.Power!);
public sealed class EndlessComboPower() : DragonPower(Balance.EndlessCombo.Power!);
public sealed class ResonancePower() : DragonPower(Balance.Resonance.Power!);
public sealed class RisingVioletPower() : DragonPower(Balance.RisingViolet);
public sealed class VioletBreathPower() : DragonPower(Balance.VioletBreath.Power!);
public sealed class CrimsonAzureFlowPower() : DragonPower(Balance.CrimsonAzureFlow.Power!);
public sealed class IronShirtPower() : DragonPower(Balance.IronShirt.Power!);
public sealed class AUnPower() : DragonPower(Balance.AUn.Power!);

public static class DragonPowers
{
    private delegate Task Applier(PlayerChoiceContext choice, Creature owner, int amount, CardModel? source);

    private static readonly Dictionary<PowerSpec, Applier> Appliers = new()
    {
        [Balance.CoiledForce] = Apply<CoiledForcePower>,
        [Balance.MountainStance.Power!] = Apply<MountainStancePower>,
        [Balance.OneBlowCreed.Power!] = Apply<OneBlowCreedPower>,
        [Balance.Unyielding.Power!] = Apply<UnyieldingPower>,
        [Balance.FlowingForm.Power!] = Apply<FlowingFormPower>,
        [Balance.BlueMastery.Power!] = Apply<BlueMasteryPower>,
        [Balance.EndlessCombo.Power!] = Apply<EndlessComboPower>,
        [Balance.Resonance.Power!] = Apply<ResonancePower>,
        [Balance.RisingViolet] = Apply<RisingVioletPower>,
        [Balance.VioletBreath.Power!] = Apply<VioletBreathPower>,
        [Balance.CrimsonAzureFlow.Power!] = Apply<CrimsonAzureFlowPower>,
        [Balance.IronShirt.Power!] = Apply<IronShirtPower>,
        [Balance.AUn.Power!] = Apply<AUnPower>,
    };

    public static Task Apply(PowerSpec spec, PlayerChoiceContext choice, Creature owner, int amount, CardModel? source) =>
        Appliers[spec](choice, owner, amount, source);

    private static async Task Apply<T>(PlayerChoiceContext choice, Creature owner, int amount, CardModel? source)
        where T : PowerModel => await PowerCmd.Apply<T>(choice, owner, amount, owner, source);
}

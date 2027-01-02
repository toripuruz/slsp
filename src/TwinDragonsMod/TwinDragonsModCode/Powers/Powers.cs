using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using TwinDragons.Rules;

namespace TwinDragonsMod.TwinDragonsModCode.Powers;

// 効果は TwinDragons.Rules/DuoCards.cs にある。特別な動きをするものは SpecialPowers.cs。
public sealed class DuoSisterBlow() : DragonPower(DuoCards.SisterBlow);
public sealed class DuoBrotherGuard() : DragonPower(DuoCards.BrotherGuard);
public sealed class DuoSingleMindPower() : DragonPower(DuoCards.SingleMind.Power!);
public sealed class DuoFierceTigerPower() : DragonPower(DuoCards.FierceTiger.Power!);
public sealed class DuoHeadlongPower() : DragonPower(DuoCards.Headlong.Power!);
public sealed class DuoSoreLoserPower() : DragonPower(DuoCards.SoreLoser.Power!);
public sealed class DuoThousandArtsPower() : DragonPower(DuoCards.ThousandArts.Power!);
public sealed class DuoCraneStancePower() : DragonPower(DuoCards.CraneStance.Power!);
public sealed class DuoFlowingWaterPower() : DragonPower(DuoCards.FlowingWater.Power!);
public sealed class DuoClarityPower() : DragonPower(DuoCards.Clarity.Power!);
public sealed class DuoResonancePower() : DragonPower(DuoCards.Resonance.Power!);
public sealed class DuoUnisonPower() : DragonPower(DuoCards.Unison.Power!);
public sealed class DuoUnisonDraught() : DragonPower(DuoCards.UnisonDraught);
public sealed class DuoTelepathyPower() : DragonPower(DuoCards.Telepathy.Power!);
public sealed class DuoCoverEachOtherPower() : DragonPower(DuoCards.CoverEachOther.Power!);
public sealed class DuoWildDancePower() : DragonPower(DuoCards.WildDance.Power!);
public sealed class DuoQuarrelPower() : DragonPower(DuoCards.Quarrel.Power!);
public sealed class DuoRampagePower() : DragonPower(DuoCards.Rampage.Power!);
public sealed class DuoFlowingFormsPower() : DragonPower(DuoCards.FlowingForms.Power!);
public sealed class DuoDisciplesPower() : DragonPower(DuoCards.Disciples.Power!);

public static class DragonPowers
{
    private delegate Task Applier(PlayerChoiceContext choice, Creature owner, int amount, Creature applier, CardModel? source);

    private static readonly Dictionary<PowerSpec, Applier> Appliers = new()
    {
        [DuoCards.SisterBlow] = Apply<DuoSisterBlow>,
        [DuoCards.BrotherGuard] = Apply<DuoBrotherGuard>,
        [DuoCards.Encore] = Apply<DuoEncore>,
        [DuoCards.UnisonDraught] = Apply<DuoUnisonDraught>,
        // 本編に同じ働きのパワーがあるもの
        [DuoCards.Vigor] = Apply<VigorPower>,
        [DuoCards.Strength] = Apply<StrengthPower>,
        [DuoCards.NextEnergy] = Apply<EnergyNextTurnPower>,
        [DuoCards.NextDraw] = Apply<DrawCardsNextTurnPower>,
        [DuoCards.Lingering] = Apply<RetainHandPower>,
        [DuoCards.StillBlock] = Apply<BlurPower>,
        [DuoCards.SingleMind.Power!] = Apply<DuoSingleMindPower>,
        [DuoCards.FierceTiger.Power!] = Apply<DuoFierceTigerPower>,
        [DuoCards.Headlong.Power!] = Apply<DuoHeadlongPower>,
        [DuoCards.SoreLoser.Power!] = Apply<DuoSoreLoserPower>,
        [DuoCards.Guts.Power!] = Apply<DuoGutsPower>,
        [DuoCards.ThousandArts.Power!] = Apply<DuoThousandArtsPower>,
        [DuoCards.CraneStance.Power!] = Apply<DuoCraneStancePower>,
        [DuoCards.FlowingWater.Power!] = Apply<DuoFlowingWaterPower>,
        [DuoCards.Clarity.Power!] = Apply<DuoClarityPower>,
        [DuoCards.Resonance.Power!] = Apply<DuoResonancePower>,
        [DuoCards.Unison.Power!] = Apply<DuoUnisonPower>,
        [DuoCards.Telepathy.Power!] = Apply<DuoTelepathyPower>,
        [DuoCards.CoverEachOther.Power!] = Apply<DuoCoverEachOtherPower>,
        [DuoCards.WildDance.Power!] = Apply<DuoWildDancePower>,
        [DuoCards.Quarrel.Power!] = Apply<DuoQuarrelPower>,
        [DuoCards.SiblingPractice.Power!] = Apply<DuoSiblingPracticePower>,
        [DuoCards.Rampage.Power!] = Apply<DuoRampagePower>,
        [DuoCards.FlowingForms.Power!] = Apply<DuoFlowingFormsPower>,
        [DuoCards.Disciples.Power!] = Apply<DuoDisciplesPower>,
    };

    public static IEnumerable<PowerSpec> Known => Appliers.Keys;

    public static Task Apply(PowerSpec spec, PlayerChoiceContext choice, Creature owner, int amount, Creature applier,
        CardModel? source) => Appliers[spec](choice, owner, amount, applier, source);

    public static int AmountOn(Creature creature, PowerSpec spec) =>
        creature.Powers.OfType<DragonPower>().FirstOrDefault(p => p.Spec == spec)?.Amount ?? 0;

    private static async Task Apply<T>(PlayerChoiceContext choice, Creature owner, int amount, Creature applier,
        CardModel? source) where T : PowerModel => await PowerCmd.Apply<T>(choice, owner, amount, applier, source);
}

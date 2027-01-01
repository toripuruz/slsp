using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using TwinDragons.Rules;

namespace TwinDragonsMod.TwinDragonsModCode.Cards;

// 数値と効果は TwinDragons.Rules/DuoCards.cs にある。クラス名がカードのIDになるので、後から変えない。
// ここでは、説明文に出てくる言葉のツールチップ(Tip)だけを付ける。

public sealed class DuoStrike : DragonCard
{
    public DuoStrike() : base(DuoCards.Strike) => WithTags(CardTag.Strike);
}

public sealed class DuoDefend : DragonCard
{
    public DuoDefend() : base(DuoCards.Defend) => WithTags(CardTag.Defend);
}

/// <summary>エンシェントの力で目覚めた姿に変わる。</summary>
public sealed class DuoVanguard() : DragonCard(DuoCards.Vanguard), BaseLib.Abstracts.ITranscendenceCard
{
    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<DuoRedAwakening>();
}

/// <summary>エンシェントの力で目覚めた姿に変わる。</summary>
public sealed class DuoRearguard() : DragonCard(DuoCards.Rearguard), BaseLib.Abstracts.ITranscendenceCard
{
    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<DuoBlueAwakening>();
}


// 赤龍
public sealed class DuoDrivingPunch() : DragonCard(DuoCards.DrivingPunch, Tip.Doom);
public sealed class DuoStepIn() : DragonCard(DuoCards.StepIn);
public sealed class DuoStomp() : DragonCard(DuoCards.Stomp, Tip.SisterBlow);
public sealed class DuoYourTurn() : DragonCard(DuoCards.YourTurn, Tip.Switch);
public sealed class DuoSignature() : DragonCard(DuoCards.Signature);
public sealed class DuoFlex() : DragonCard(DuoCards.Flex, Tip.Charge);
public sealed class DuoRoundhouse() : DragonCard(DuoCards.Roundhouse);
public sealed class DuoFullStomach() : DragonCard(DuoCards.FullStomach, Tip.Charge);
public sealed class DuoLegSweep() : DragonCard(DuoCards.LegSweep);
public sealed class DuoAllOut() : DragonCard(DuoCards.AllOut, Tip.Doom);
public sealed class DuoUndaunted() : DragonCard(DuoCards.Undaunted, Tip.Charge);
public sealed class DuoSingleMind() : DragonCard(DuoCards.SingleMind, Tip.SisterBlow);
public sealed class DuoIronShoulder() : DragonCard(DuoCards.IronShoulder);
public sealed class DuoExplosiveForce() : DragonCard(DuoCards.ExplosiveForce, Tip.Charge);
public sealed class DuoFierceTiger() : DragonCard(DuoCards.FierceTiger, Tip.Charge);
public sealed class DuoWindUp() : DragonCard(DuoCards.WindUp);
public sealed class DuoReckless() : DragonCard(DuoCards.Reckless);
public sealed class DuoThrill() : DragonCard(DuoCards.Thrill, Tip.Charge);
public sealed class DuoOnceMore() : DragonCard(DuoCards.OnceMore, Tip.Charge | Tip.SisterBlow);
public sealed class DuoSpirit() : DragonCard(DuoCards.Spirit);
public sealed class DuoGroundStomp() : DragonCard(DuoCards.GroundStomp, Tip.Charge);
public sealed class DuoSunset() : DragonCard(DuoCards.Sunset, Tip.Charge | Tip.SisterBlow);
public sealed class DuoFlameDance() : DragonCard(DuoCards.FlameDance);
public sealed class DuoHeadlong() : DragonCard(DuoCards.Headlong, Tip.Charge);
public sealed class DuoHundredPaces() : DragonCard(DuoCards.HundredPaces, Tip.Charge);
public sealed class DuoSoreLoser() : DragonCard(DuoCards.SoreLoser, Tip.Doom | Tip.Strength);
public sealed class DuoSkyShaker() : DragonCard(DuoCards.SkyShaker, Tip.Charge);
public sealed class DuoGuts() : DragonCard(DuoCards.Guts, Tip.Doom);
public sealed class DuoAllHands() : DragonCard(DuoCards.AllHands);
public sealed class DuoRampage() : DragonCard(DuoCards.Rampage, Tip.Charge | Tip.Doom);

// 青龍
public sealed class DuoPalmStrike() : DragonCard(DuoCards.PalmStrike, Tip.Doom);
public sealed class DuoWhirlKick() : DragonCard(DuoCards.WhirlKick);
public sealed class DuoParry() : DragonCard(DuoCards.Parry, Tip.Doom);
public sealed class DuoPullingHand() : DragonCard(DuoCards.PullingHand, Tip.Switch);
public sealed class DuoHundredFlowers() : DragonCard(DuoCards.HundredFlowers, Tip.Doom);
public sealed class DuoDiscern() : DragonCard(DuoCards.Discern, Tip.Doom);
public sealed class DuoLeapBack() : DragonCard(DuoCards.LeapBack);
public sealed class DuoBrush() : DragonCard(DuoCards.Brush);
public sealed class DuoLinkedPalms() : DragonCard(DuoCards.LinkedPalms);
public sealed class DuoCircleStep() : DragonCard(DuoCards.CircleStep, Tip.Charge);
public sealed class DuoMindsEye() : DragonCard(DuoCards.MindsEye, Tip.BrotherGuard);
public sealed class DuoThousandArts() : DragonCard(DuoCards.ThousandArts, Tip.Doom);
public sealed class DuoFeint() : DragonCard(DuoCards.Feint, Tip.Doom);
public sealed class DuoCraneStance() : DragonCard(DuoCards.CraneStance);
public sealed class DuoPressurePoint() : DragonCard(DuoCards.PressurePoint, Tip.Doom);
public sealed class DuoOneMove() : DragonCard(DuoCards.OneMove, Tip.Doom);
public sealed class DuoNeutralize() : DragonCard(DuoCards.Neutralize, Tip.Doom);
public sealed class DuoFlowingWater() : DragonCard(DuoCards.FlowingWater, Tip.Doom);
public sealed class DuoDeepBreath() : DragonCard(DuoCards.DeepBreath, Tip.Doom);
public sealed class DuoComposure() : DragonCard(DuoCards.Composure);
public sealed class DuoWristThrow() : DragonCard(DuoCards.WristThrow);
public sealed class DuoSwallowReturn() : DragonCard(DuoCards.SwallowReturn, Tip.Switch);
public sealed class DuoThousandHands() : DragonCard(DuoCards.ThousandHands, Tip.Doom);
public sealed class DuoClarity() : DragonCard(DuoCards.Clarity, Tip.Charge | Tip.BrotherGuard | Tip.Doom);
public sealed class DuoShadowlessKick() : DragonCard(DuoCards.ShadowlessKick, Tip.Doom);
public sealed class DuoStrikeFirst() : DragonCard(DuoCards.StrikeFirst);
public sealed class DuoClairvoyance() : DragonCard(DuoCards.Clairvoyance);
public sealed class DuoHiddenPoint() : DragonCard(DuoCards.HiddenPoint, Tip.Doom);
public sealed class DuoWaterMirror() : DragonCard(DuoCards.WaterMirror);
public sealed class DuoOldTrade() : DragonCard(DuoCards.OldTrade, Tip.Doom);
public sealed class DuoFlowingForms() : DragonCard(DuoCards.FlowingForms);

// 紫龍
public sealed class DuoQuickChange() : DragonCard(DuoCards.QuickChange);
public sealed class DuoTwinDragonPalm() : DragonCard(DuoCards.TwinDragonPalm, Tip.Switch);
public sealed class DuoPairedWings() : DragonCard(DuoCards.PairedWings);
public sealed class DuoCrimsonAzureKick() : DragonCard(DuoCards.CrimsonAzureKick, Tip.Switch);
public sealed class DuoHomeCooking() : DragonCard(DuoCards.HomeCooking);
public sealed class DuoYinYangPalm() : DragonCard(DuoCards.YinYangPalm, Tip.Switch);
public sealed class DuoResonance() : DragonCard(DuoCards.Resonance, Tip.Switch);
public sealed class DuoThreeLegged() : DragonCard(DuoCards.ThreeLegged, Tip.Switch);
public sealed class DuoScolding() : DragonCard(DuoCards.Scolding, Tip.Doom);
public sealed class DuoTelepathy() : DragonCard(DuoCards.Telepathy, Tip.Switch);
public sealed class DuoCoverEachOther() : DragonCard(DuoCards.CoverEachOther, Tip.Switch);
public sealed class DuoSiblingPractice() : DragonCard(DuoCards.SiblingPractice);
public sealed class DuoAscension() : DragonCard(DuoCards.Ascension, Tip.Switch);
public sealed class DuoUnison() : DragonCard(DuoCards.Unison, Tip.Switch | Tip.SisterBlow | Tip.BrotherGuard);
public sealed class DuoWildDance() : DragonCard(DuoCards.WildDance, Tip.Switch | Tip.Strength);
public sealed class DuoCombination() : DragonCard(DuoCards.Combination, Tip.Switch | Tip.SisterBlow | Tip.BrotherGuard);
public sealed class DuoDoubles() : DragonCard(DuoCards.Doubles);
public sealed class DuoDragonTruth() : DragonCard(DuoCards.DragonTruth, Tip.Switch);
public sealed class DuoQuarrel() : DragonCard(DuoCards.Quarrel, Tip.Switch);
public sealed class DuoRedAwakening() : DragonCard(DuoCards.RedAwakening, Tip.SisterBlow);
public sealed class DuoBlueAwakening() : DragonCard(DuoCards.BlueAwakening, Tip.BrotherGuard);
public sealed class DuoRally() : DragonCard(DuoCards.Rally);
public sealed class DuoLeaveItToMe() : DragonCard(DuoCards.LeaveItToMe, Tip.Switch);
public sealed class DuoPiggyback() : DragonCard(DuoCards.Piggyback);
public sealed class DuoDisciples() : DragonCard(DuoCards.Disciples, Tip.Strength);
public sealed class DuoDragonFeast() : DragonCard(DuoCards.DragonFeast);
public sealed class DuoShadowFist() : DragonCard(DuoCards.ShadowFist);

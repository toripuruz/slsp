using MegaCrit.Sts2.Core.Entities.Cards;
using TwinDragons.Rules;

namespace TwinDragonsMod.TwinDragonsModCode.Cards;

// 数値と効果は TwinDragons.Rules/Balance.cs にある。クラス名がカードのIDになるので、後から変えない。

// 初期デッキ
public sealed class StrikeTwinDragons : DragonCard
{
    public StrikeTwinDragons() : base(Balance.Strike) => WithTags(CardTag.Strike);
}

public sealed class DefendTwinDragons : DragonCard
{
    public DefendTwinDragons() : base(Balance.Defend) => WithTags(CardTag.Defend);
}

public sealed class CrushingFist() : DragonCard(Balance.CrushingFist);
public sealed class FlowingStrikes() : DragonCard(Balance.FlowingStrikes);

// 赤龍
public sealed class CoiledPunch() : DragonCard(Balance.CoiledPunch);
public sealed class IronStance() : DragonCard(Balance.IronStance);
public sealed class RedDragonSkybreaker() : DragonCard(Balance.RedDragonSkybreaker);
public sealed class BattleCry() : DragonCard(Balance.BattleCry);
public sealed class ChargeUp() : DragonCard(Balance.ChargeUp);
public sealed class PiercingForce() : DragonCard(Balance.PiercingForce);
public sealed class MountainStance() : DragonCard(Balance.MountainStance);
public sealed class OneBlowCreed() : DragonCard(Balance.OneBlowCreed);
public sealed class Unyielding() : DragonCard(Balance.Unyielding);
public sealed class RedDragonSunset() : DragonCard(Balance.RedDragonSunset);
public sealed class DragonBlood() : DragonCard(Balance.DragonBlood);

// 青龍
public sealed class SwallowTriple() : DragonCard(Balance.SwallowTriple);
public sealed class FlowingParry() : DragonCard(Balance.FlowingParry);
public sealed class BlueDragonFlurry() : DragonCard(Balance.BlueDragonFlurry);
public sealed class DoublePalm() : DragonCard(Balance.DoublePalm);
public sealed class CalmMind() : DragonCard(Balance.CalmMind);
public sealed class FlowingForm() : DragonCard(Balance.FlowingForm);
public sealed class BlueMastery() : DragonCard(Balance.BlueMastery);
public sealed class EndlessCombo() : DragonCard(Balance.EndlessCombo);
public sealed class BlueDragonShadowless() : DragonCard(Balance.BlueDragonShadowless);

// 紫龍
public sealed class TwinDragonPalm() : DragonCard(Balance.TwinDragonPalm);

public sealed class CrimsonAzureCombo : DragonCard
{
    public CrimsonAzureCombo() : base(Balance.CrimsonAzureCombo) => WithTip(DragonKeywords.Crossing);
}

public sealed class YinYangPalm : DragonCard
{
    public YinYangPalm() : base(Balance.YinYangPalm) => WithTip(DragonKeywords.Crossing);
}

public sealed class Resonance : DragonCard
{
    public Resonance() : base(Balance.Resonance) => WithTip(DragonKeywords.Crossing);
}

public sealed class CrimsonAzureFlow : DragonCard
{
    public CrimsonAzureFlow() : base(Balance.CrimsonAzureFlow) => WithTip(DragonKeywords.Crossing);
}

public sealed class InStride : DragonCard
{
    public InStride() : base(Balance.InStride) => WithTip(DragonKeywords.Harmony);
}
public sealed class SpiralThrust() : DragonCard(Balance.SpiralThrust);
public sealed class VioletBreath() : DragonCard(Balance.VioletBreath);
public sealed class VioletDragonAscension() : DragonCard(Balance.VioletDragonAscension);

// 共通
public sealed class InSync() : DragonCard(Balance.InSync);

public sealed class BackToBack : DragonCard
{
    public BackToBack() : base(Balance.BackToBack) => WithTip(DragonKeywords.Harmony);
}

public sealed class AUn : DragonCard
{
    public AUn() : base(Balance.AUn) => WithTip(DragonKeywords.Crossing);
}

// 軸に関係ないカード
public sealed class StraightPunch() : DragonCard(Balance.StraightPunch);
public sealed class RoundhouseKick() : DragonCard(Balance.RoundhouseKick);
public sealed class LeapBack() : DragonCard(Balance.LeapBack);
public sealed class SelfDefense() : DragonCard(Balance.SelfDefense);
public sealed class DeepBreath() : DragonCard(Balance.DeepBreath);
public sealed class IronShirt() : DragonCard(Balance.IronShirt);
public sealed class SecretPill() : DragonCard(Balance.SecretPill);
public sealed class QuakeStomp() : DragonCard(Balance.QuakeStomp);
public sealed class IronShoulder() : DragonCard(Balance.IronShoulder);
public sealed class LowSweep() : DragonCard(Balance.LowSweep);
public sealed class PressurePoints() : DragonCard(Balance.PressurePoints);

// 守りと手札を整えるカード
public sealed class IronWall() : DragonCard(Balance.IronWall);
public sealed class Immovable() : DragonCard(Balance.Immovable);
public sealed class GlidingStep() : DragonCard(Balance.GlidingStep);
public sealed class DeflectingPalms() : DragonCard(Balance.DeflectingPalms);
public sealed class TwinDragonGuard() : DragonCard(Balance.TwinDragonGuard);
public sealed class CircleWalk() : DragonCard(Balance.CircleWalk);
public sealed class ReadTheFlow() : DragonCard(Balance.ReadTheFlow);
public sealed class Regroup() : DragonCard(Balance.Regroup);

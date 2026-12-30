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

// 青龍
public sealed class SwallowTriple() : DragonCard(Balance.SwallowTriple);
public sealed class FlowingParry() : DragonCard(Balance.FlowingParry);
public sealed class BlueDragonFlurry() : DragonCard(Balance.BlueDragonFlurry);

// 紫龍
public sealed class TwinDragonPalm() : DragonCard(Balance.TwinDragonPalm);

public sealed class CrimsonAzureCombo : DragonCard
{
    public CrimsonAzureCombo() : base(Balance.CrimsonAzureCombo) => WithTip(DragonKeywords.Crossing);
}

// 共通
public sealed class InSync() : DragonCard(Balance.InSync);

public sealed class BackToBack : DragonCard
{
    public BackToBack() : base(Balance.BackToBack) => WithTip(DragonKeywords.Harmony);
}

using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace TwinDragonsMod.TwinDragonsModCode.Cards;

public static class DragonKeywords
{
    [CustomEnum("RED_DRAGON"), KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword RedDragon;

    [CustomEnum("BLUE_DRAGON"), KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword BlueDragon;

    [CustomEnum("PURPLE_DRAGON"), KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword PurpleDragon;

    // 以下は説明文の中で使い、ツールチップだけを出す
    [CustomEnum("CHARGE")] public static CardKeyword Charge;
    [CustomEnum("SWITCH")] public static CardKeyword Switch;
}

/// <summary>カードに付けるツールチップ。</summary>
[Flags]
public enum Tip
{
    None = 0,
    Switch = 1,
    Charge = 2,
    SisterBlow = 4,
    BrotherGuard = 8,
    Doom = 16,
    Strength = 32,
}

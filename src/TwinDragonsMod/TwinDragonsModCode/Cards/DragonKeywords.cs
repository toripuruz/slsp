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
    [CustomEnum("HAKKEI")] public static CardKeyword Hakkei;
    [CustomEnum("HARMONY")] public static CardKeyword Harmony;
    [CustomEnum("CROSSING")] public static CardKeyword Crossing;
}

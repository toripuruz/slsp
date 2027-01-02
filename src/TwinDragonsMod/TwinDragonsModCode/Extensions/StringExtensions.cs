using Godot;
using TwinDragons.Rules;

namespace TwinDragonsMod.TwinDragonsModCode.Extensions;

/// <summary>画像のパス。専用の絵がまだ無い時は仮の絵を使う。</summary>
public static class StringExtensions
{
    public static string ImagePath(this string path) => $"{MainFile.ResPath}/images/{path}";
    public static string CharacterUiPath(this string file) => $"charui/{file}".ImagePath();

    public static string CardImagePath(this string file, DragonType type) =>
        OrFallback($"card_portraits/{file}", $"card_portraits/card_{type.ToString().ToLowerInvariant()}.png");

    public static string BigCardImagePath(this string file, DragonType type) =>
        OrFallback($"card_portraits/big/{file}", $"card_portraits/big/card_{type.ToString().ToLowerInvariant()}.png");

    public static string RelicImagePath(this string file) =>
        OrFallback($"relics/{file}", file.EndsWith("_outline.png") ? "relics/relic_outline.png" : "relics/relic.png");

    public static string BigRelicImagePath(this string file) => OrFallback($"relics/big/{file}", "relics/big/relic.png");

    public static string PotionImagePath(this string file) => $"potions/{file}".ImagePath();

    public static string PowerImagePath(this string file) => OrFallback($"powers/{file}", "powers/power.png");
    public static string BigPowerImagePath(this string file) => OrFallback($"powers/big/{file}", "powers/big/power.png");

    private static string OrFallback(string path, string fallback) =>
        ResourceLoader.Exists(path.ImagePath()) ? path.ImagePath() : fallback.ImagePath();
}

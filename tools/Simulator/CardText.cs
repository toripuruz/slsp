using System.Text.Json;
using System.Text.RegularExpressions;
using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>MODの日本語テキストを読み、カード名と説明文を作る。</summary>
public static class CardText
{
    private static readonly Dictionary<string, string> Loc = Load();

    private static Dictionary<string, string> Load() => new[] { "cards.json", "powers.json", "ki.json", "kata.json", "duo.json" }.SelectMany(file =>
    {
        using var doc = JsonDocument.Parse(typeof(CardText).Assembly.GetManifestResourceStream(file)!);
        return doc.RootElement.EnumerateObject().Select(p => (p.Name, Text: p.Value.GetString()!)).ToArray();
    }).ToDictionary(p => p.Name, p => p.Text);

    private static string Id(string name) =>
        "TWINDRAGONSMOD-" + Regex.Replace(name, "(?<!^)([A-Z]|[0-9])", "_$1").ToUpperInvariant();

    public static string Name(SimCard card) => Loc[Id(card.Spec.Name) + ".title"] + (card.Upgraded ? "+" : "");

    /// <summary>「兄妹の版」で、使った時の一言。ほかの版にはない。</summary>
    public static string? Line(SimCard card) => Loc.GetValueOrDefault(Id(card.Spec.Name) + ".line");

    /// <summary>[gold]…[/gold] は残す。</summary>
    public static string Description(SimCard card)
    {
        // ゲームの中だけで出る「今の合計」は省く
        var source = Regex.Replace(Loc[Id(card.Spec.Name) + ".description"], @"\{ShowsTotal:.*\|\}$", "", RegexOptions.Singleline);
        var text = Regex.Replace(source, @"\{(\w+):(diff|energyIcons)\(\)\}", m =>
            card.Var(m.Groups[1].Value) + (m.Groups[2].Value == "energyIcons" ? "エナジー" : ""));
        return Regex.Replace(text, @"\{IfUpgraded:show:([^|}]*)\|([^}]*)\}", m => m.Groups[card.Upgraded ? 1 : 2].Value);
    }

    public static string PowerName(SimPower power) => Loc[Id(power.Spec.Name) + ".title"];

    public static string PowerDescription(SimPower power) =>
        Regex.Replace(Loc[Id(power.Spec.Name) + ".smartDescription"], @"\[/?(blue|gold)\]", "").Replace("{Amount}", power.Amount.ToString());

    public static string KataName(Kata kata) => kata switch { Kata.Fist => "拳", Kata.Palm => "掌", Kata.Kick => "脚", _ => "歩" };

    /// <summary>「兄妹の版」での、カードの持ち主。</summary>
    public static string OwnerName(DragonType type) => type switch
    {
        DragonType.Red => "妹",
        DragonType.Blue => "兄",
        DragonType.Purple => "二人",
        _ => "共通",
    };

    public static string TypeName(DragonType type) => type switch
    {
        DragonType.Red => "赤龍",
        DragonType.Blue => "青龍",
        DragonType.Purple => "紫龍",
        _ => "共通",
    };
}

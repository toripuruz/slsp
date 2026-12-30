using System.Text.Json;
using System.Text.RegularExpressions;
using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>MODの日本語テキストを読み、カード名と説明文を作る。</summary>
public static class CardText
{
    private static readonly Dictionary<string, string> Loc = Load();

    private static Dictionary<string, string> Load()
    {
        using var doc = JsonDocument.Parse(typeof(CardText).Assembly.GetManifestResourceStream("cards.json")!);
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
    }

    private static string Id(CardSpec spec) =>
        "TWINDRAGONSMOD-" + Regex.Replace(spec.Name, "(?<!^)([A-Z])", "_$1").ToUpperInvariant();

    public static string Name(SimCard card) => Loc[Id(card.Spec) + ".title"] + (card.Upgraded ? "+" : "");

    /// <summary>[gold]…[/gold] は残す。</summary>
    public static string Description(SimCard card)
    {
        var text = Regex.Replace(Loc[Id(card.Spec) + ".description"], @"\{(\w+):(diff|energyIcons)\(\)\}", m =>
            card.Var(m.Groups[1].Value) + (m.Groups[2].Value == "energyIcons" ? "エナジー" : ""));
        return Regex.Replace(text, @"\{IfUpgraded:show:([^|}]*)\|([^}]*)\}", m => m.Groups[card.Upgraded ? 1 : 2].Value);
    }

    public static string TypeName(DragonType type) => type switch
    {
        DragonType.Red => "赤龍",
        DragonType.Blue => "青龍",
        DragonType.Purple => "紫龍",
        _ => "共通",
    };
}

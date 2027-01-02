using System.Text;
using System.Text.RegularExpressions;

namespace TwinDragonsMod.TwinDragonsModCode.Editor;

/// <summary>編集画面に見せられない文章だった時に投げる。文面はそのまま画面に出す。</summary>
public sealed class TextMistake(string message) : Exception(message);

/// <summary>文章に入れられる数字。画面では {ダメージ}、ゲームでは {Damage:diff()} のように書く。</summary>
public sealed record TextNumber(string Label, string Raw, string Name);

/// <summary>
/// ゲームの文章の書き方と、編集画面の書き方を行き来する。
/// 【…】は金色の文字、{…}は数字、〈…〉は戦闘中だけ最後に出る行。
/// </summary>
public static partial class FriendlyText
{
    private const string GoldOpen = "[gold]", GoldClose = "[/gold]", CombatOpen = "{ShowsTotal:\n", CombatClose = "|}";

    [GeneratedRegex(@"\{IfUpgraded:show:([^{}|]*)\|([^{}|]*)\}")]
    private static partial Regex RawUpgrade();

    [GeneratedRegex("^強化後「([^「」]*)」強化前「([^「」]*)」$")]
    private static partial Regex FriendlyUpgrade();

    public static string FromGame(string raw, IReadOnlyList<TextNumber> numbers)
    {
        var text = RawUpgrade().Replace(raw, "{強化後「$1」強化前「$2」}");
        foreach (var n in numbers) text = text.Replace(n.Raw, $"{{{n.Label}}}");
        return text.Replace(GoldOpen, "【").Replace(GoldClose, "】").Replace(CombatOpen, "〈").Replace(CombatClose, "〉");
    }

    public static string ToGame(string friendly, IReadOnlyList<TextNumber> numbers)
    {
        var text = friendly.Replace("\r\n", "\n").Replace('｛', '{').Replace('｝', '}').TrimEnd();
        if (text.Length == 0) throw new TextMistake("文章が空です。");

        var result = new StringBuilder();
        bool gold = false, combat = false;
        for (var i = 0; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '【':
                    if (gold) throw new TextMistake("【 の中に、もう1つ【 があります。");
                    (gold, _) = (true, result.Append(GoldOpen));
                    break;
                case '】':
                    if (!gold) throw new TextMistake("】 に対になる【 がありません。");
                    (gold, _) = (false, result.Append(GoldClose));
                    break;
                case '〈':
                    if (numbers.All(n => n.Name != "Total")) throw new TextMistake("〈 〉は、{合計} が使えるカードだけで使えます。");
                    if (combat || gold) throw new TextMistake("〈 の前で、【 か〈 が閉じていません。");
                    (combat, _) = (true, result.Append(CombatOpen));
                    break;
                case '〉':
                    if (!combat || gold) throw new TextMistake("〉 に対になる〈 がないか、中の【 が閉じていません。");
                    (combat, _) = (false, result.Append(CombatClose));
                    break;
                case '{':
                    var end = text.IndexOf('}', i);
                    if (end < 0) throw new TextMistake("{ が } で閉じていません。");
                    result.Append(Number(text[(i + 1)..end], numbers));
                    i = end;
                    break;
                case '}': throw new TextMistake("} に対になる { がありません。");
                case '[' or ']' or '\\' or '|':
                    throw new TextMistake($"「{text[i]}」は使えません。金色にする時は【 】で囲んでください。");
                default: result.Append(text[i]); break;
            }
        }
        if (gold) throw new TextMistake("【 が 】 で閉じていません。");
        if (combat) throw new TextMistake("〈 が 〉 で閉じていません。");
        return result.ToString();
    }

    private static string Number(string inside, IReadOnlyList<TextNumber> numbers)
    {
        if (numbers.FirstOrDefault(n => n.Label == inside) is { } number) return number.Raw;
        var upgrade = FriendlyUpgrade().Match(inside);
        if (upgrade.Success && !inside.AsSpan().ContainsAny("[]\\|【】〈〉"))
            return $"{{IfUpgraded:show:{upgrade.Groups[1].Value}|{upgrade.Groups[2].Value}}}";
        var usable = numbers.Count == 0 ? "ここでは数字を使えません。"
            : $"使えるのは {string.Join("、", numbers.Select(n => $"{{{n.Label}}}"))} です。";
        throw new TextMistake($"{{{inside}}} という数字はありません。{usable}");
    }
}

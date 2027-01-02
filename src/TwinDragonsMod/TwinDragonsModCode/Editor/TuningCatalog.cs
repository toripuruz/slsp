using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using TwinDragons.Rules;

namespace TwinDragonsMod.TwinDragonsModCode.Editor;

/// <summary>調整した分だけを入れたファイルの中身。数値は [通常, 強化後]、強化のないものは [数値]。文章はゲームの書き方。</summary>
public sealed class TuningData
{
    public SortedDictionary<string, int[]> Numbers { get; set; } = [];
    public SortedDictionary<string, string> Texts { get; set; } = [];
}

/// <summary>直せる数値1つ。</summary>
public sealed record NumberItem(string Key, string Label, int[] Default, int Min, int Max, Action<int[]> Set);

/// <summary>直せる文章1つ。Keyは「ファイル名/文章のキー」。</summary>
public sealed record TextItem(string Key, string Table, string Entry, string Part, string Default, IReadOnlyList<TextNumber> Numbers);

public sealed record CardItem(CardSpec Spec, NumberItem? Cost, IReadOnlyList<(string Var, NumberItem Number)> Vars, TextItem Title, TextItem Text);

/// <summary>直せるものの一覧。作った時点の DuoCards と日本語の文章を、元の値として覚える。ゲーム本体には触らない。</summary>
public sealed partial class TuningCatalog
{
    public const string Prefix = "TWINDRAGONSMOD-";
    private static readonly string[] OtherTables = ["powers", "card_keywords", "static_hover_tips", "relics", "potions"];

    private static readonly Dictionary<string, string> Labels = new()
    {
        [V.Damage] = "ダメージ", [V.Block] = "ブロック", [V.Hits] = "回数", [V.Draw] = "引く枚数", [V.Energy] = "エナジー",
        [V.Doom] = "破滅", [V.SelfDoom] = "自分の破滅", [V.Calm] = "減らす破滅", [V.Charge] = "ため", [V.Blow] = "妹の一撃",
        [V.Power] = "効果の量", [V.PerCharge] = "ため1つごと", [V.PerDeck] = "デッキのカードごと", [V.PerHand] = "手札1枚ごと",
        [V.PerTurnCross] = "このターンの交代ごと", [V.PerCross] = "この戦闘の交代ごと", [V.Kinds] = "必要な交代の回数",
        [V.Weak] = "脱力", [V.Vulnerable] = "弱体", [V.Force] = "活力", [V.RetainGrowth] = "保留するたび", [V.Bonus] = "加える枚数",
        ["Total"] = "合計", ["Amount"] = "量", ["Turns"] = "残りターン", ["Guard"] = "兄の守り", ["Heal"] = "回復",
        ["DoomPower"] = "破滅", ["Switches"] = "交代の回数",
    };

    public IReadOnlyList<CardItem> Cards { get; }
    /// <summary>カード以外の数値。レリックなどに写されるので、ゲームを起動した時にだけ入れる。</summary>
    public IReadOnlyList<NumberItem> Basics { get; }
    public IReadOnlyList<TextItem> OtherTexts { get; }

    private readonly Dictionary<string, NumberItem> _numbers;
    private readonly Dictionary<string, TextItem> _texts;
    private readonly HashSet<string> _basicKeys;

    /// <param name="readTable">文章のファイル名から、中のJSONを読む。</param>
    public TuningCatalog(Func<string, string> readTable)
    {
        Dictionary<string, string> Table(string name) => JsonSerializer.Deserialize<Dictionary<string, string>>(readTable(name))!;

        var cardTexts = Table("cards");
        Cards = [.. DuoCards.All.Select(spec => Card(spec, cardTexts))];
        Basics = BasicNumbers();
        OtherTexts = [.. OtherTables.SelectMany(table => Table(table)
            .Where(t => t.Key.StartsWith(Prefix, StringComparison.Ordinal))
            .Select(t => OtherText(table, t.Key, t.Value)))];

        _basicKeys = [.. Basics.Select(n => n.Key)];
        _numbers = Cards.SelectMany(c => c.Vars.Select(v => v.Number).Concat(c.Cost is { } cost ? [cost] : []))
            .Concat(Basics).ToDictionary(n => n.Key);
        _texts = Cards.SelectMany(c => new[] { c.Title, c.Text }).Concat(OtherTexts).ToDictionary(t => t.Key);
    }

    /// <summary>DLLに入っている日本語の文章から作る。</summary>
    public static TuningCatalog FromAssembly() => new(table => ReadResource($"jpn.{table}.json"));

    public static string ReadResource(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name) ?? throw new FileNotFoundException(name);
        return new StreamReader(stream).ReadToEnd();
    }

    public NumberItem? Number(string key) => _numbers.GetValueOrDefault(key);
    public TextItem? Text(string key) => _texts.GetValueOrDefault(key);

    public static string Label(string var) => Labels.GetValueOrDefault(var, var);

    [GeneratedRegex("(?<=[a-z])(?=[A-Z0-9])")]
    private static partial Regex WordStart();
    /// <summary>ゲームがクラス名から作るID。DuoStepIn なら TWINDRAGONSMOD-DUO_STEP_IN。</summary>
    public static string EntryOf(string className) => Prefix + WordStart().Replace(className, "_").ToUpperInvariant();

    /// <summary>数値を入れ直す。dataにないものは元の値に戻る。</summary>
    public void ApplyNumbers(TuningData data, bool basics)
    {
        foreach (var n in _numbers.Values)
            if (basics || !_basicKeys.Contains(n.Key))
                n.Set(data.Numbers.GetValueOrDefault(n.Key, n.Default));
    }

    /// <summary>ゲームの表に重ねる文章。直していないものも入れて、前に直した分を元に戻せるようにする。</summary>
    public Dictionary<string, string> TextsFor(string table, TuningData data) => _texts.Values.Where(t => t.Table == table)
        .ToDictionary(t => t.Entry, t => data.Texts.GetValueOrDefault(t.Key, t.Default));

    public IEnumerable<string> Tables => _texts.Values.Select(t => t.Table).Distinct();

    public static bool InRange(NumberItem item, int[]? value) =>
        value != null && value.Length == item.Default.Length && value.All(v => v >= item.Min && v <= item.Max);

    /// <summary>
    /// 手で書き換えたファイルや、カードが減った後のファイルでもゲームが止まらないように、使えない項目と元の値のままの項目を除く。
    /// </summary>
    public TuningData Clean(TuningData data)
    {
        var clean = new TuningData();
        foreach (var (key, value) in data.Numbers)
            if (Number(key) is { } item && InRange(item, value) && !value.SequenceEqual(item.Default)) clean.Numbers[key] = value;
        foreach (var (key, raw) in data.Texts)
            if (Text(key) is { } item && raw != item.Default && IsSafe(raw, item)) clean.Texts[key] = raw;
        return clean;
    }

    private static bool IsSafe(string? raw, TextItem item)
    {
        if (raw == null) return false;
        try { return FriendlyText.ToGame(FriendlyText.FromGame(raw, item.Numbers), item.Numbers) == raw; }
        catch (TextMistake) { return false; }
    }

    private static CardItem Card(CardSpec spec, Dictionary<string, string> texts)
    {
        var entry = EntryOf(spec.Name);
        var description = texts[entry + ".description"];

        NumberItem VarItem(string name, Num num) => new($"{spec.Name}.{name}", Label(name), [num.Base, num.Upgraded],
            name == V.Hits ? 1 : 0, 999,
            v => spec.Vars = new Dictionary<string, Num>(spec.Vars) { [name] = new(v[0], v[1]) });

        // コストXのカードは、払うエナジーが決まっていない
        var cost = spec.CostsAll ? null : new NumberItem($"{spec.Name}.Cost", "コスト", [spec.Cost, Math.Max(0, spec.Cost + spec.UpgradeCostBy)], 0, 9,
            v => (spec.Cost, spec.UpgradeCostBy) = (v[0], v[1] - v[0]));

        var numbers = spec.Vars.Keys.Concat(spec.Extra != null ? ["Total"] : []).Select(name => new TextNumber(Label(name),
            Written(description, name) ?? (name == V.Energy ? "{Energy:energyIcons()}" : $"{{{name}:diff()}}"), name)).ToArray();

        return new CardItem(spec, cost, [.. spec.Vars.Select(v => (v.Key, VarItem(v.Key, v.Value)))],
            new TextItem($"cards/{entry}.title", "cards", entry + ".title", "title", texts[entry + ".title"], []),
            new TextItem($"cards/{entry}.description", "cards", entry + ".description", "description", description, numbers));
    }

    private static string? Written(string text, string name)
    {
        var found = Regex.Match(text, $@"\{{{name}(:[^{{}}]*)?\}}");
        return found.Success ? found.Value : null;
    }

    [GeneratedRegex(@"\[blue\]\{(\w+)\}\[/blue\]|\{(\w+)(?::(?!show)[^{}|]*)?\}")]
    private static partial Regex AnyNumber();

    /// <summary>カード以外では、元の文章に出てくる数字だけを使える。</summary>
    private static TextItem OtherText(string table, string entry, string text)
    {
        var numbers = AnyNumber().Matches(text).Select(m => (Raw: m.Value, Name: m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value))
            .DistinctBy(n => n.Name).Select(n => new TextNumber(Label(n.Name), n.Raw, n.Name)).ToArray();
        return new TextItem($"{table}/{entry}", table, entry, entry[(entry.LastIndexOf('.') + 1)..], text, numbers);
    }

    private static NumberItem[] BasicNumbers()
    {
        static NumberItem Item(string key, string label, int value, Action<int> set, int min = 0) => new(key, label, [value], min, 999, v => set(v[0]));
        return
        [
            Item("StartingHp", "双龍：初期HP", DuoCards.StartingHp, v => DuoCards.StartingHp = v, 1),
            Item("StartingGold", "双龍：初期ゴールド", DuoCards.StartingGold, v => DuoCards.StartingGold = v),
            Item("FullCharge", "全体への一撃と兄の破滅が出る「ため」の数", DuoCards.FullCharge, v => DuoCards.FullCharge = v, 1),
            Item("StartBlow", "対の龍佩：妹の一撃", DuoCards.StartBlow, v => DuoCards.StartBlow = v, 1),
            Item("StartGuard", "対の龍佩：兄の守り", DuoCards.StartGuard, v => DuoCards.StartGuard = v, 1),
            Item("PearlBlow", "双龍の宝珠：妹の一撃", DuoCards.PearlBlow, v => DuoCards.PearlBlow = v, 1),
            Item("PearlGuard", "双龍の宝珠：兄の守り", DuoCards.PearlGuard, v => DuoCards.PearlGuard = v, 1),
            Item("SandbagCharge", "朝稽古の砂袋：ため", DuoItems.SandbagCharge, v => DuoItems.SandbagCharge = v),
            Item("PorridgeHeal", "夜食の粥：回復", DuoItems.PorridgeHeal, v => DuoItems.PorridgeHeal = v),
            Item("SleeveDoom", "袖の暗器：破滅", DuoItems.SleeveDoom, v => DuoItems.SleeveDoom = v),
            Item("BellSwitches", "対の鈴：交代の回数", DuoItems.BellSwitches, v => DuoItems.BellSwitches = v, 1),
            Item("BellDamage", "対の鈴：ダメージ", DuoItems.BellDamage, v => DuoItems.BellDamage = v),
            Item("BellBlock", "対の鈴：ブロック", DuoItems.BellBlock, v => DuoItems.BellBlock = v),
            Item("BowlCharge", "おかわりの椀：必要なため", DuoItems.BowlCharge, v => DuoItems.BowlCharge = v, 1),
            Item("BowlEnergy", "おかわりの椀：エナジー", DuoItems.BowlEnergy, v => DuoItems.BowlEnergy = v),
            Item("BreathCharge", "龍の息吹：ため", DuoItems.BreathCharge, v => DuoItems.BreathCharge = v),
            Item("SootheDoom", "鎮めの薬：破滅", DuoItems.SootheDoom, v => DuoItems.SootheDoom = v),
        ];
    }
}

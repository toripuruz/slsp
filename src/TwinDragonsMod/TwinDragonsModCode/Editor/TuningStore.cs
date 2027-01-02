using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using TwinDragons.Rules;

namespace TwinDragonsMod.TwinDragonsModCode.Editor;

/// <summary>調整のファイルを読み書きし、編集画面とやりとりする。</summary>
/// <param name="path">調整のファイル。ゲームは mods の中の .json をMODの説明だと思って読むので、別の拡張子にする。</param>
/// <param name="apply">保存した後に、動いているゲームへ反映する。反映できるまで待つ。</param>
public sealed class TuningStore(TuningCatalog catalog, string path, Func<TuningData, Task> apply)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    private readonly SemaphoreSlim _gate = new(1);
    private int _revision = 1;

    public TuningCatalog Catalog => catalog;
    public TuningData Data { get; private set; } = new();

    /// <summary>ファイルを読む。壊れていれば元の値のまま始め、壊れたファイルは名前を変えて残す。</summary>
    /// <returns>壊れていた時の説明。</returns>
    public string? Load()
    {
        if (!File.Exists(path)) return null;
        try
        {
            Data = catalog.Clean(JsonSerializer.Deserialize<TuningData>(File.ReadAllText(path), Json)!);
            return null;
        }
        catch (Exception e)
        {
            try { File.Copy(path, path + ".broken", true); } catch (IOException) { }
            return $"{path}: {e.Message}";
        }
    }

    public sealed record SaveRequest(int Revision, Dictionary<string, int[]> Numbers, Dictionary<string, string> Texts);
    public sealed record Mistake(string Key, string Message);

    /// <summary>画面から届いた「元と違うもの全部」で置き換える。1つでも間違いがあれば、何も変えない。</summary>
    public async Task<(int Status, object Body)> Save(SaveRequest request)
    {
        await _gate.WaitAsync();
        try
        {
            if (request.Revision != _revision)
                return (409, new { message = "別の画面で先に保存されています。このページを読み込み直してください。" });

            var (data, mistakes) = Check(request);
            if (mistakes.Count > 0) return (400, new { message = "直す所があります。まだ保存していません。", mistakes });

            try { Write(data); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return (500, new { message = $"ファイルに書けませんでした。まだ保存していません。({e.Message})" });
            }
            Data = data;
            _revision++;

            try { await apply(data); }
            catch (Exception e)
            {
                return (200, new { state = State(), warning = $"保存しましたが、動いているゲームには反映できませんでした。ゲームを再起動すると反映されます。({e.Message})" });
            }
            return (200, new { state = State() });
        }
        finally { _gate.Release(); }
    }

    private (TuningData, List<Mistake>) Check(SaveRequest request)
    {
        var data = new TuningData();
        List<Mistake> mistakes = [];
        foreach (var (key, value) in request.Numbers)
        {
            if (catalog.Number(key) is not { } item) mistakes.Add(new(key, "知らない項目です。"));
            else if (!TuningCatalog.InRange(item, value)) mistakes.Add(new(key, $"{item.Label}は{item.Min}から{item.Max}までの整数にしてください。"));
            else data.Numbers[key] = value;
        }
        foreach (var (key, friendly) in request.Texts)
        {
            if (catalog.Text(key) is not { } item) { mistakes.Add(new(key, "知らない項目です。")); continue; }
            try { data.Texts[key] = FriendlyText.ToGame(friendly, item.Numbers); }
            catch (TextMistake e) { mistakes.Add(new(key, e.Message)); }
        }
        return (catalog.Clean(data), mistakes);
    }

    private void Write(TuningData data)
    {
        var next = path + ".new";
        File.WriteAllText(next, JsonSerializer.Serialize(data, Json));
        if (File.Exists(path)) File.Copy(path, path + ".bak", true);
        File.Move(next, path, true);
    }

    public object State() => new
    {
        revision = _revision,
        cards = catalog.Cards.Select(c => new
        {
            id = c.Spec.Name,
            type = c.Spec.Type.ToString(),
            kind = c.Spec.Kind.ToString(),
            rarity = c.Spec.Rarity.ToString(),
            costsAll = c.Spec.CostsAll,
            all = c.Spec.TargetsAll,
            exhaust = c.Spec.Exhaust,
            retain = c.Spec.Retain,
            conditional = c.Spec.Extra != null || c.Spec.IsPrimed != null,
            handsOver = c.Spec.HandsOver,
            cost = c.Cost == null ? null : View(c.Cost),
            vars = c.Vars.Select(v => new { name = v.Var, item = View(v.Number) }),
            title = View(c.Title),
            text = View(c.Text),
        }),
        basics = catalog.Basics.Select(View),
        others = catalog.OtherTexts.Select(View),
    };

    private object View(NumberItem n) => new
    {
        key = n.Key, label = n.Label, min = n.Min, max = n.Max, original = n.Default, now = Data.Numbers.GetValueOrDefault(n.Key, n.Default),
    };

    private object View(TextItem t) => new
    {
        key = t.Key, table = t.Table, entry = t.Entry, part = t.Part,
        original = FriendlyText.FromGame(t.Default, t.Numbers),
        now = FriendlyText.FromGame(Data.Texts.GetValueOrDefault(t.Key, t.Default), t.Numbers),
        numbers = t.Numbers.Select(n => new { label = n.Label, name = n.Name }),
    };
}

using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Runs;
using TwinDragonsMod.TwinDragonsModCode.Cards;

namespace TwinDragonsMod.TwinDragonsModCode.Editor;

/// <summary>
/// カード調整ツールをゲームにつなぐ。保存した調整は起動のたびに入れる。
/// 編集画面は、MODのフォルダに card-editor.url がある時だけ動く。人に配る時は、このファイルを外せば画面は開かない。
/// </summary>
public static class TuningInGame
{
    private const string Shortcut = "card-editor.url", SaveFile = "card-tuning.txt";

    private static TuningStore? _store;
    private static EditorServer? _server;

    public static void Start()
    {
        try
        {
            var folder = Path.GetDirectoryName(typeof(TuningInGame).Assembly.Location);
            if (string.IsNullOrEmpty(folder)) return;
            _store = new TuningStore(TuningCatalog.FromAssembly(), Path.Combine(folder, SaveFile), ApplyWhileRunning);
            if (_store.Load() is { } problem) MainFile.Logger.Error($"調整のファイルを読めないので、元の数値で始めます。{problem}");
            _store.Catalog.ApplyNumbers(_store.Data, basics: true);

            if (!File.Exists(Path.Combine(folder, Shortcut))) return;
            var server = new EditorServer(_store, TuningCatalog.ReadResource("editor.html"), m => MainFile.Logger.Error(m));
            server.Start();
            _server = server;
            MainFile.Logger.Info($"カード調整ツール: http://localhost:{EditorServer.DefaultPort}/ (F8キーでも開く)");
        }
        catch (Exception e)
        {
            // ツールが動かなくても、ゲームは遊べるようにする
            MainFile.Logger.Error($"カード調整ツールを始められませんでした。{e}");
        }
    }

    /// <summary>サーバーは別のスレッドで動くので、ゲームのスレッドに渡して終わるまで待つ。</summary>
    private static Task ApplyWhileRunning(TuningData data)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Callable.From(() =>
        {
            try
            {
                ApplyNow(data);
                done.SetResult();
            }
            catch (Exception e)
            {
                MainFile.Logger.Error($"調整を反映できませんでした。{e}");
                done.SetException(e);
            }
        }).CallDeferred();
        return done.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private static void ApplyNow(TuningData data)
    {
        _store!.Catalog.ApplyNumbers(data, basics: false);
        MergeTexts(LocManager.Instance);

        // 先に見本(図鑑や報酬の元になる1枚)、次に今のランで持っているカード
        foreach (var card in ModelDb.AllCards.OfType<DragonCard>()) card.TakeNewNumbers();
        if (RunManager.Instance?.DebugOnlyGetState() is not { } run) return;
        foreach (var card in run.Players.SelectMany(p => p.Piles).SelectMany(p => p.Cards).Distinct().OfType<DragonCard>().ToArray())
        {
            card.TakeNewNumbers();
            if (card.Pile?.Type == PileType.Hand) NCard.FindOnTable(card)?.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
        }
    }

    /// <summary>直せるのは日本語の文章だけ。</summary>
    private static void MergeTexts(LocManager loc)
    {
        if (_store == null || loc.Language != "jpn") return;
        foreach (var table in _store.Catalog.Tables) loc.GetTable(table).MergeWith(_store.Catalog.TextsFor(table, _store.Data));
    }

    /// <summary>起動した時と言語を変えた時に、ゲームは文章を読み直す。</summary>
    [HarmonyPatch(typeof(LocManager), nameof(LocManager.SetLanguage))]
    private static class AfterLanguageLoads
    {
        private static void Postfix(LocManager __instance)
        {
            try { MergeTexts(__instance); }
            catch (Exception e) { MainFile.Logger.Error($"調整した文章を入れられませんでした。{e}"); }
        }
    }

    [HarmonyPatch(typeof(NGame), nameof(NGame._Input))]
    private static class OpenWithF8
    {
        private static void Postfix(InputEvent inputEvent)
        {
            if (_server != null && inputEvent is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F8 })
                OS.ShellOpen($"http://localhost:{EditorServer.DefaultPort}/");
        }
    }
}

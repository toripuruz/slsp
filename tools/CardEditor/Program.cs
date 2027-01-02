using TwinDragonsMod.TwinDragonsModCode.Editor;

// 編集画面だけを、ゲームなしで動かす。使い方: dotnet run --project tools/CardEditor -- 調整のファイル
var path = Path.GetFullPath(args.Length > 0 ? args[0] : "card-tuning.txt");
var catalog = TuningCatalog.FromAssembly();
var store = new TuningStore(catalog, path, data =>
{
    catalog.ApplyNumbers(data, basics: false);
    return Task.CompletedTask;
});
if (store.Load() is { } problem) Console.Error.WriteLine($"調整のファイルを読めません。{problem}");
catalog.ApplyNumbers(store.Data, basics: true);
using var server = new EditorServer(store, TuningCatalog.ReadResource("editor.html"), Console.Error.WriteLine);
server.Start();
Console.WriteLine($"http://localhost:{EditorServer.DefaultPort}/ を開いてください。保存先: {path}  止める時は Ctrl+C");
await Task.Delay(Timeout.Infinite);

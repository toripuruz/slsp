using System.Net;
using System.Text;
using System.Text.Json;

namespace TwinDragonsMod.TwinDragonsModCode.Editor;

/// <summary>編集画面を、このPCのブラウザにだけ見せる小さなサーバー。</summary>
public sealed class EditorServer(TuningStore store, string page, Action<string> log) : IDisposable
{
    /// <summary>card-editor.url と同じ番号にする。</summary>
    public const int DefaultPort = 48115;

    private readonly HttpListener _listener = new();
    private string _origin = "";

    public void Start(int port = DefaultPort)
    {
        _origin = $"http://localhost:{port}";
        _listener.Prefixes.Add(_origin + "/");
        _listener.Start();
        _ = Task.Run(Listen);
    }

    public void Dispose() => _listener.Close();

    private async Task Listen()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try { context = await _listener.GetContextAsync(); }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException) { return; }
            _ = Answer(context);
        }
    }

    private async Task Answer(HttpListenerContext context)
    {
        try
        {
            var (status, type, body) = await Respond(context.Request);
            var bytes = Encoding.UTF8.GetBytes(body);
            context.Response.StatusCode = status;
            context.Response.ContentType = type + "; charset=utf-8";
            context.Response.Headers["Cache-Control"] = "no-store";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        }
        catch (Exception e)
        {
            log($"カード調整ツール: {e}");
            context.Response.Abort();
        }
    }

    private async Task<(int, string, string)> Respond(HttpListenerRequest request)
    {
        // 他のサイトを開いている間に、そのページから読み書きされないようにする
        var origin = request.Headers["Origin"];
        if (request.UserHostName != _origin["http://".Length..] || (origin != null && origin != _origin))
            return (403, "text/plain", "このPCの編集画面からだけ使えます。");

        switch (request.HttpMethod, request.Url!.AbsolutePath)
        {
            case ("GET", "/"): return (200, "text/html", page);
            case ("GET", "/state"): return (200, "application/json", JsonSerializer.Serialize(store.State(), TuningStore.Json));
            case ("POST", "/save"):
                if (request.ContentType?.StartsWith("application/json") != true) return (415, "text/plain", "JSONで送ってください。");
                TuningStore.SaveRequest? save;
                try { save = await JsonSerializer.DeserializeAsync<TuningStore.SaveRequest>(request.InputStream, TuningStore.Json); }
                catch (JsonException) { save = null; }
                if (save is not { Numbers: not null, Texts: not null } || save.Texts.Values.Contains(null!))
                    return (400, "application/json", """{"message":"送られた内容を読めませんでした。"}""");
                var (status, body) = await store.Save(save);
                return (status, "application/json", JsonSerializer.Serialize(body, TuningStore.Json));
            default: return (404, "text/plain", "ありません。");
        }
    }
}

using SoundHop.Streaming;
using SoundHop.Audio;
using System.Net;
using System.Net.WebSockets;
using System.Text;

internal static class SessionChecks
{
    public static async Task Run(Action<bool,string> check)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        var cancel = deadline.Token;
        check(Lan.IsPrivate(IPAddress.Parse("172.16.1.1")) &&
            !Lan.IsPrivate(IPAddress.Parse("172.32.1.1")) && !Lan.IsPrivate(IPAddress.Parse("8.8.8.8")), "private IP boundaries");
        await using var session = new Session(IPAddress.Loopback, Output.ToneId);
        await session.StartAsync();
        var uri = new Uri(session.Link);
        string origin = uri.GetLeftPart(UriPartial.Authority);
        string key = uri.Fragment.Substring(1);
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = uri };
        check((await http.GetAsync("/other", cancel)).StatusCode == HttpStatusCode.NotFound, "limited resource set");
        http.DefaultRequestHeaders.Host = "example.org";
        check((await http.GetAsync("/", cancel)).StatusCode == HttpStatusCode.Forbidden, "host filter");
        var ws = new Uri($"ws://{uri.Authority}/listen");

        async Task<ClientWebSocket> Open(string secret, string? from = null)
        {
            var client = new ClientWebSocket();
            client.Options.Proxy = null;
            client.Options.SetRequestHeader("Origin", from ?? origin);
            try
            {
                await client.ConnectAsync(ws, cancel);
                await client.SendAsync(Encoding.ASCII.GetBytes(secret), WebSocketMessageType.Text, true, cancel);
                return client;
            }
            catch { client.Dispose(); throw; }
        }

        var rejected = false;
        try { using var wrong = await Open(key, "https://example.org"); }
        catch (WebSocketException) { rejected = true; }
        check(rejected, "cross-origin WebSocket denied");
        var buffer = new byte[8192];
        async Task<WebSocketReceiveResult> Read(ClientWebSocket socket) =>
            await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancel);

        using (var invalid = await Open(new string('x', 32)))
            check((await Read(invalid)).CloseStatus == WebSocketCloseStatus.PolicyViolation, "invalid session denied");
        using var valid = await Open(key);
        check(Encoding.ASCII.GetString(buffer, 0, (await Read(valid)).Count) == "ready", "authenticated");
        using (var second = await Open(key))
            check((int?)(await Read(second)).CloseStatus == 4009, "one listener at a time");

        WebSocketReceiveResult frame;
        do { frame = await Read(valid); } while (frame.MessageType == WebSocketMessageType.Text);
        check(frame.MessageType == WebSocketMessageType.Binary && frame.Count == 1920, "10 ms PCM packet");
        await valid.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "stop", cancel);
        while (session.Listener != null) await Task.Delay(20, cancel);
        using var again = await Open(key);
        check((await Read(again)).MessageType == WebSocketMessageType.Text && session.Listener != null, "reconnect after release");
        await using var another = new Session(IPAddress.Loopback, Output.ToneId);
        await another.StartAsync();
        check(new Uri(another.Link).Fragment != uri.Fragment, "key rotation");
    }
}

using System.Net;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Logging;
using SoundHop.Audio;

namespace SoundHop.Streaming;

internal sealed class Session : IAsyncDisposable
{
    readonly IPAddress address;
    readonly string source;
    readonly string key = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    readonly CancellationTokenSource lifetime = new();
    readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    WebApplication? app;
    Task? capture;
    Channel<byte[]>? destination;
    int peak;
    string? listener;
    public string? Listener => Volatile.Read(ref listener);
    public string Link { get; private set; } = "";
    public Exception? Failure => capture?.Exception?.GetBaseException();
    public int ReadPeak() => Interlocked.Exchange(ref peak, 0);

    internal Session(IPAddress address, string source)
    {
        if (!Lan.IsPrivate(address) && !IPAddress.IsLoopback(address))
            throw new ArgumentException("Chỉ hỗ trợ địa chỉ mạng nội bộ.");
        this.address = address;
        this.source = source;
    }

    public async Task StartAsync()
    {
        if (capture != null) throw new InvalidOperationException("Phiên đã được mở.");
        capture = Task.Factory.StartNew(() =>
        {
            try { Loopback.Capture(source, Publish, () => started.TrySetResult(), lifetime.Token); }
            catch (Exception ex) { started.TrySetException(ex); throw; }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(6));

        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
        {
            Args = Array.Empty<string>(), ContentRootPath = AppContext.BaseDirectory
        });
        builder.Logging.ClearProviders();
        builder.WebHost.UseSetting(WebHostDefaults.PreventHostingStartupKey, "true");
        builder.WebHost.ConfigureKestrel(o =>
        {
            o.AddServerHeader = false;
            o.Limits.MaxConcurrentConnections = 32;
            o.Limits.MaxConcurrentUpgradedConnections = 8;
            o.Limits.MaxRequestBodySize = 0;
            o.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(6);
            o.Listen(address, 0, listen => listen.Protocols = HttpProtocols.Http1);
        });
        app = builder.Build();
        app.UseWebSockets();
        app.Run(Handle);
        await app.StartAsync(lifetime.Token);
        Link = app.Urls.Single().TrimEnd('/') + "/#" + key;
    }

    void Publish(byte[] bytes)
    {
        int max = 0;
        foreach (var v in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, short>(bytes))
            max = Math.Max(max, Math.Abs((int)v));
        if (max > Volatile.Read(ref peak)) Volatile.Write(ref peak, max);
        Volatile.Read(ref destination)?.Writer.TryWrite(bytes);
    }

    async Task Handle(HttpContext ctx)
    {
        var remote = ctx.Connection.RemoteIpAddress;
        string host = $"{address}:{ctx.Connection.LocalPort}";
        var request = ctx.Request;
        var response = ctx.Response;
        if (remote is null || !(Lan.IsPrivate(remote) || IPAddress.IsLoopback(remote)) ||
            request.Host.Value != host || request.Method != "GET")
        { response.StatusCode = 403; return; }

        response.Headers.CacheControl = "no-store";
        response.Headers["X-Content-Type-Options"] = "nosniff";
        response.Headers["Referrer-Policy"] = "no-referrer";
        response.Headers["Content-Security-Policy"] =
            $"default-src 'none'; script-src 'self'; style-src 'self'; connect-src ws://{host}; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
        switch (request.Path.Value)
        {
            case "/":
                await Asset(ctx, "index.html", "text/html"); return;
            case "/app.css":
                await Asset(ctx, "app.css", "text/css"); return;
            case "/app.js":
                await Asset(ctx, "app.js", "text/javascript"); return;
            case "/listen":
                if (!ctx.WebSockets.IsWebSocketRequest || request.Headers.Origin != $"http://{host}")
                { response.StatusCode = 403; return; }
                await Listen(ctx, remote.ToString());
                return;
            default: response.StatusCode = 404; return;
        }
    }

    static async Task Asset(HttpContext context, string name, string mime)
    {
        using var stream = typeof(Session).Assembly.GetManifestResourceStream("SoundHop.Web." + name);
        if (stream is null) { context.Response.StatusCode = 404; return; }
        context.Response.ContentType = mime + "; charset=utf-8";
        context.Response.ContentLength = stream.Length;
        await stream.CopyToAsync(context.Response.Body, context.RequestAborted);
    }

    async Task Listen(HttpContext context, string ip)
    {
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, lifetime.Token);
        var token = stop.Token;
        var buffer = new byte[64];
        Channel<byte[]>? owned = null;
        try
        {
            stop.CancelAfter(TimeSpan.FromSeconds(4));
            var hello = await socket.ReceiveAsync(buffer.AsMemory(), token);
            if (hello.MessageType != WebSocketMessageType.Text || !hello.EndOfMessage ||
                !CryptographicOperations.FixedTimeEquals(buffer.AsSpan(0, hello.Count), Encoding.ASCII.GetBytes(key)))
            {
                await socket.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, "invalid", token);
                return;
            }
            var pipe = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(6)
            {
                SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.DropOldest
            });
            if (Interlocked.CompareExchange(ref destination, pipe, null) != null)
            {
                await socket.CloseOutputAsync((WebSocketCloseStatus)4009, "busy", token);
                return;
            }

            owned = pipe;
            Volatile.Write(ref listener, ip);
            stop.CancelAfter(TimeSpan.FromSeconds(18));
            await socket.SendAsync("ready"u8.ToArray(), WebSocketMessageType.Text, true, token);
            Task input = Watch(socket, buffer, stop);
            Task output = Pump(socket, pipe.Reader, token);
            await Task.WhenAny(input, output);
            stop.Cancel();
            await Task.WhenAll(input, output);
        }
        catch (Exception e) when (e is OperationCanceledException or WebSocketException or IOException) { }
        finally
        {
            if (owned is not null)
            {
                Volatile.Write(ref listener, null);
                Interlocked.CompareExchange(ref destination, null, owned);
            }
        }
    }

    static async Task Watch(WebSocket socket, byte[] buffer, CancellationTokenSource stop)
    {
        while (!stop.IsCancellationRequested)
        {
            var item = await socket.ReceiveAsync(buffer.AsMemory(), stop.Token);
            if (item.MessageType != WebSocketMessageType.Text || !item.EndOfMessage ||
                !buffer.AsSpan(0, item.Count).SequenceEqual("ping"u8)) return;
            stop.CancelAfter(TimeSpan.FromSeconds(18));
        }
    }

    static async Task Pump(WebSocket socket, ChannelReader<byte[]> reader, CancellationToken token)
    {
        long next = 0;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        while (!token.IsCancellationRequested)
        {
            if (Environment.TickCount64 >= next)
            {
                timeout.CancelAfter(3000);
                await socket.SendAsync("alive"u8.ToArray(), WebSocketMessageType.Text, true, timeout.Token);
                next = Environment.TickCount64 + 2000;
            }
            if (reader.TryRead(out var bytes))
            {
                timeout.CancelAfter(3000);
                await socket.SendAsync(bytes, WebSocketMessageType.Binary, true, timeout.Token);
            }
            else
            {
                // When Windows is silent there are no packets. Still send heartbeats.
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(token);
                wait.CancelAfter(1000);
                try { await reader.WaitToReadAsync(wait.Token); }
                catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        lifetime.Cancel();
        if (app != null)
        {
            using var deadline = new CancellationTokenSource(2500);
            try { await app.StopAsync(deadline.Token); }
            catch (OperationCanceledException) { }
            await app.DisposeAsync();
        }
        if (capture != null)
        {
            try { await capture.WaitAsync(TimeSpan.FromSeconds(3)); }
            catch (Exception) when (capture.IsCompleted) { /* StartAsync or Failure reports this. */ }
        }
        lifetime.Dispose();
    }
}

using System.Net;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Windows;
using SoundHop.Audio;

namespace SoundHop;

// Run through the packaged entry point, including the actual WPF Loaded event.
// Only the generated test tone is sent and the socket binds to loopback.
internal static class PackageTest
{
    internal static int Run()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var window = new MainWindow { Opacity = 0, ShowInTaskbar = false, ShowActivated = false };
        window.ContentRendered += async (_, _) =>
        {
            int exit = 2;
            try
            {
                if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "HUONG-DAN.html")))
                    throw new FileNotFoundException();
                await window.BeginAsync(IPAddress.Loopback, Output.ToneId);
                var uri = new Uri(window.CurrentLink ?? throw new InvalidOperationException());
                using var deadline = new CancellationTokenSource(6000);
                using var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = uri };
                foreach (string path in new[] { "/", "/app.css", "/app.js" })
                {
                    var data = await http.GetStringAsync(path, deadline.Token);
                    if (data.Length < 200) throw new InvalidDataException();
                }
                using var socket = new ClientWebSocket();
                socket.Options.Proxy = null;
                socket.Options.SetRequestHeader("Origin", uri.GetLeftPart(UriPartial.Authority));
                await socket.ConnectAsync(new Uri("ws://" + uri.Authority + "/listen"), deadline.Token);
                await socket.SendAsync(Encoding.ASCII.GetBytes(uri.Fragment[1..]), WebSocketMessageType.Text, true, deadline.Token);
                var bytes = new byte[2048];
                while (!deadline.IsCancellationRequested)
                {
                    var msg = await socket.ReceiveAsync(bytes.AsMemory(), deadline.Token);
                    if (msg.MessageType == WebSocketMessageType.Close) break;
                    if (msg.MessageType == WebSocketMessageType.Binary && msg.Count == 1920 && bytes.Any(b => b != 0))
                    { exit = 0; break; }
                }
            }
            catch { exit = 3; }
            finally
            {
                await window.StopAsync();
                window.Close();
                app.Shutdown(exit);
            }
        };
        return app.Run(window);
    }
}

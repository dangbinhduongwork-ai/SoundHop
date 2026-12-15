using System.Net;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SoundHop;
using SoundHop.Audio;

internal static class WindowChecks
{
    public static void Run()
    {
        var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var ui = new MainWindow();
                void Snapshot(string which)
                {
                    var size = new Size(866,564);
                    var visual = (FrameworkElement)ui.Content;
                    visual.Measure(size);
                    visual.Arrange(new Rect(size));
                    visual.UpdateLayout();
                    var bmp = new RenderTargetBitmap(866,564,96,96,PixelFormats.Pbgra32);
                    bmp.Render(visual);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bmp));
                    Directory.CreateDirectory("out");
                    using var output = File.Create("out/" + which + ".png");
                    encoder.Save(output);
                }
                var dispatcher = Dispatcher.CurrentDispatcher;
                dispatcher.InvokeAsync(async () =>
                {
                    try
                    {
                        Snapshot("desktop");
                        await ui.BeginAsync(IPAddress.Loopback, Output.ToneId);
                        var link = ui.CurrentLink ?? throw new Exception(ui.Hint.Text);
                        if (!ui.Copy.IsEnabled || !link.StartsWith("http://127.0.0.1:"))
                            throw new Exception("Missing session");
                        await Task.Delay(220);
                        Snapshot("pair");
                        await ui.StopAsync();
                        if (ui.Qr.Source != null || ui.Copy.IsEnabled || ui.CurrentLink != null)
                            throw new Exception("Stale QR after stop");
                        await ui.BeginAsync(IPAddress.Loopback, Output.ToneId);
                        if (ui.CurrentLink is null || ui.CurrentLink == link) throw new Exception("Restart failed");
                        await ui.StopAsync();
                        ui.Close();
                        result.TrySetResult();
                    }
                    catch (Exception ex) { result.TrySetException(ex); }
                    finally { dispatcher.InvokeShutdown(); }
                });
                Dispatcher.Run();
            }
            catch (Exception ex) { result.TrySetException(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        result.Task.WaitAsync(TimeSpan.FromSeconds(18)).GetAwaiter().GetResult();
        Console.WriteLine("PASS WPF rendering, start, stop, QR removal and restart");
    }
}

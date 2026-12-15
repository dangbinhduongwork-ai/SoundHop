using SoundHop.Audio;
using System.Runtime.InteropServices;

static void Check(bool ok, string name)
{
    if (!ok) throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name);
}

if (args.Contains("--cable"))
{
    try { await CableCheck.Run(); }
    catch (Exception error) { Console.Error.WriteLine(error); Environment.ExitCode = 1; }
    return;
}

if (args.Contains("--devices"))
{
    var devices = Output.List();
    foreach (var device in devices) Console.WriteLine(device.Name);
    if (devices.Count > 2)
    {
        using var stop = new CancellationTokenSource(1100);
        int frames = 0;
        Loopback.Capture("", pcm => frames += pcm.Length / 4, () => Console.WriteLine("WASAPI started"), stop.Token);
        Console.WriteLine($"Captured {frames} frames (silence may produce 0)");
    }
    return;
}
using (var stop = new CancellationTokenSource(3000))
{
    var left = false;
    var right = false;
    Loopback.Capture(Output.ToneId, data =>
    {
        var samples = MemoryMarshal.Cast<byte, short>(data);
        for (int i = 0; i < samples.Length; i += 2)
        {
            if (!left && samples[i + 1] != 0) throw new Exception("Unexpected right channel");
            left |= samples[i] != 0;
            right |= samples[i + 1] != 0;
        }
        if (right) stop.Cancel();
    }, () => {}, stop.Token);
    Check(left && right, "stereo diagnostic tone and cancellation");
}

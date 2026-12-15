using SoundHop.Audio;
using SoundHop;
using System.Runtime.InteropServices;

if (args.Contains("--window"))
{
    try { WindowChecks.Run(); }
    catch (Exception e) { Console.Error.WriteLine(e); Environment.ExitCode = 1; }
    return;
}

if (args.Length == 2 && args[0] == "--qr")
{
    File.WriteAllBytes(args[1], PairingCode.Pixels("http://192.168.123.254:65535/#0123456789abcdef0123456789abcdef"));
    return;
}

if (args.Contains("--serve-cable"))
{
    string id = Output.List().First(device => device.Name == "CABLE Input (VB-Audio Virtual Cable)").Id;
    await using var host = new SoundHop.Streaming.Session(System.Net.IPAddress.Loopback, id);
    await host.StartAsync();
    Console.WriteLine(host.Link);
    while (await Console.In.ReadLineAsync() == "tone")
    {
        if (host.Listener != null) CableCheck.Render(id);
    }
    return;
}

if (args.Contains("--serve"))
{
    await using var host = new SoundHop.Streaming.Session(System.Net.IPAddress.Loopback, Output.ToneId);
    await host.StartAsync();
    Console.WriteLine(host.Link);
    await Console.In.ReadLineAsync();
    return;
}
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
try { await SessionChecks.Run(Check); }
catch (Exception e) { Console.Error.WriteLine(e); Environment.ExitCode = 1; }

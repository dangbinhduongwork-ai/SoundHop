using System.Runtime.InteropServices;
using SoundHop.Audio;
using static SoundHop.Audio.CoreAudio;

// Opt-in hardware test. Never change or play through the user's default endpoint.
internal static class CableCheck
{
    [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IRender
    {
        void GetBuffer(uint count, out IntPtr data);
        void ReleaseBuffer(uint count, uint flags);
    }

    public static async Task Run()
    {
        var cable = Output.List().First(d => d.Name.Contains("CABLE Input (VB-Audio Virtual Cable)", StringComparison.OrdinalIgnoreCase));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        List<short> data = new();
        var capture = Task.Run(() => Loopback.Capture(cable.Id, bytes =>
            data.AddRange(MemoryMarshal.Cast<byte, short>(bytes).ToArray()), () => ready.SetResult(), stop.Token));
        try
        {
            if (await Task.WhenAny(ready.Task, capture, Task.Delay(2000)) != ready.Task)
                throw new Exception("No capture", capture.Exception);
            Render(cable.Id);
            await Task.Delay(120);
        }
        finally { stop.Cancel(); await capture; }

        double Match(int channel, int frequency)
        {
            double real = 0, imaginary = 0;
            for (int i = channel; i < data.Count; i += 2)
            {
                double angle = (i / 2) * 2 * Math.PI * frequency / Loopback.Rate;
                real += Math.Cos(angle) * data[i];
                imaginary += Math.Sin(angle) * data[i];
            }
            return Math.Sqrt(real*real + imaginary*imaginary) / Math.Max(1, data.Count / 2);
        }
        double left = Match(0, 440), right = Match(1, 880);
        Console.WriteLine($"VB-CABLE {data.Count / 2} frames. L 440 Hz {left:F1}, R 880 Hz {right:F1}");
        if (left < 10 || right < 10 || left < Match(0, 880) * 5 || right < Match(1, 440) * 5)
            throw new Exception("Stereo capture failed.");
        Console.WriteLine("PASS Windows render and loopback on VB-CABLE");
    }

    internal static void Render(string id)
    {
        var devices = (IDevices)new Enumerator();
        devices.GetDevice(id, out var output);
        var guid = typeof(IClient).GUID;
        output.Activate(ref guid, 23, IntPtr.Zero, out object clientObject);
        var client = (IClient)clientObject;
        var format = new WaveFormat { Tag=1, Channels=2, Rate=48000, BlockAlign=4, BytesPerSecond=192000, Bits=16 };
        client.Initialize(0, 0x88000000, 5_000_000, 0, ref format, IntPtr.Zero);
        guid = typeof(IRender).GUID;
        client.GetService(ref guid, out var renderObject);
        var render = (IRender)renderObject;
        const int frames = 14400;
        short[] samples = new short[frames * 2];
        for (int i = 0; i < frames; i++)
        {
            samples[2 * i] = (short)(2400 * Math.Sin(i * 440 * 2 * Math.PI / 48000));
            samples[2 * i + 1] = (short)(2400 * Math.Sin(i * 880 * 2 * Math.PI / 48000));
        }
        render.GetBuffer(frames, out var ptr);
        Marshal.Copy(samples, 0, ptr, samples.Length);
        render.ReleaseBuffer(frames, 0);
        client.Start();
        Thread.Sleep(350);
        client.Stop();
        Release(renderObject); Release(clientObject); Release(output); Release(devices);
    }
}

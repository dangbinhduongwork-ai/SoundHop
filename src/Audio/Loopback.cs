using System.Runtime.InteropServices;
using static SoundHop.Audio.CoreAudio;

namespace SoundHop.Audio;

internal record Output(string Id, string Name)
{
    public const string ToneId = "@test";
    public override string ToString() => Name;
    public static List<Output> List()
    {
        var list = new List<Output> { new("", "Đầu ra mặc định của Windows") };
        var devices = (IDevices)new Enumerator();
        CoreAudio.ICollection? collection = null;
        try
        {
            devices.EnumAudioEndpoints(0, 1, out collection);
            collection.GetCount(out var count);
            for (uint i = 0; i < count; i++)
            {
                IDevice? device = null;
                IProperties? properties = null;
                try
                {
                    collection.Item(i, out device);
                    device.GetId(out string id);
                    device.OpenPropertyStore(0, out properties);
                    var key = new PropertyKey { Category = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Id = 14 };
                    properties.GetValue(ref key, out var prop);
                    try
                    {
                        if (prop.Type == 31 && Marshal.PtrToStringUni(prop.Text) is string name)
                            list.Add(new(id, name));
                    }
                    finally { PropVariantClear(ref prop); }
                }
                catch (COMException) { /* Unplugged during enumeration. */ }
                finally { Release(properties); Release(device); }
            }
        }
        finally { Release(collection); Release(devices); }
        list.Add(new(ToneId, "Âm thử • Trái rồi phải"));
        return list;
    }
}

internal static class Loopback
{
    public const int Rate = 48000;
    public const int BytesPerFrame = 4;

    // All WASAPI operations and COM releases stay on the same MTA worker.
    internal static void Capture(string id, Action<byte[]> send, Action ready, CancellationToken stop)
    {
        if (id == Output.ToneId) { TestSignal(send, ready, stop); return; }

        var devices = (IDevices)new Enumerator();
        IDevice? output = null;
        object? clientObject = null, serviceObject = null;
        try
        {
            if (id.Length == 0) devices.GetDefaultAudioEndpoint(0, 1, out output);
            else devices.GetDevice(id, out output);
            var iid = typeof(IClient).GUID;
            output.Activate(ref iid, 23, IntPtr.Zero, out clientObject);
            var client = (IClient)clientObject;
            var format = new WaveFormat { Tag = 1, Channels = 2, Rate = Rate, BytesPerSecond = Rate * BytesPerFrame,
                BlockAlign = BytesPerFrame, Bits = 16 };
            const uint loopback = 0x20000, autoPcm = 0x80000000, quality = 0x8000000;
            client.Initialize(0, loopback | autoPcm | quality, 1_000_000, 0, ref format, IntPtr.Zero);
            iid = typeof(ICapture).GUID;
            client.GetService(ref iid, out serviceObject);
            var capture = (ICapture)serviceObject;
            client.Start();
            try
            {
                ready();
                while (!stop.WaitHandle.WaitOne(4))
                {
                    capture.GetNextPacketSize(out var size);
                    while (size > 0 && !stop.IsCancellationRequested)
                    {
                        capture.GetBuffer(out var data, out var frames, out var flags, IntPtr.Zero, IntPtr.Zero);
                        if (frames == 0) break;
                        byte[] pcm;
                        try
                        {
                            pcm = new byte[checked((int)frames * BytesPerFrame)];
                            if ((flags & 2) == 0) Marshal.Copy(data, pcm, 0, pcm.Length);
                        }
                        finally { capture.ReleaseBuffer(frames); }
                        send(pcm);
                        capture.GetNextPacketSize(out size);
                    }
                }
            }
            finally { client.Stop(); }
        }
        finally
        {
            Release(serviceObject); Release(clientObject); Release(output); Release(devices);
        }
    }

    // Two short, quiet notes per cycle. Generated only in diagnostic mode.
    private static void TestSignal(Action<byte[]> send, Action ready, CancellationToken stop)
    {
        ready();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        long tick = 0;
        while (!stop.IsCancellationRequested)
        {
            int pos = (int)(tick % 240);
            var samples = new short[960];
            if (pos < 130 && pos % 75 < 45)
            {
                int side = pos / 75;
                for (int i = 0; i < 480; i++)
                {
                    double time = ((pos % 75) * 480 + i) / (double)Rate;
                    double fade = Math.Min(1, Math.Min(time, .45 - time) * 50);
                    samples[i * 2 + side] = (short)(3500 * fade * Math.Sin(2 * Math.PI * (side == 0 ? 440 : 660) * time));
                }
            }
            send(MemoryMarshal.AsBytes(samples.AsSpan()).ToArray());
            tick++;
            long wait = tick * 10 - clock.ElapsedMilliseconds;
            if (wait > 0) stop.WaitHandle.WaitOne((int)wait);
            if (wait < -30) tick = clock.ElapsedMilliseconds / 10;
        }
    }
}

using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace SoundHop.Streaming;

internal record Lan(IPAddress Address, string Name, bool Gateway)
{
    public override string ToString() => $"{Name}   ·   {Address}";

    internal static bool IsPrivate(IPAddress address)
    {
        var b = address.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 ||
            b[0] == 172 && b[1] >= 16 && b[1] <= 31);
    }

    internal static List<Lan> Available()
    {
        var list = new List<Lan>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up ||
                nic.NetworkInterfaceType is NetworkInterfaceType.Tunnel or NetworkInterfaceType.Loopback) continue;
            var props = nic.GetIPProperties();
            bool gateway = props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork);
            foreach (var item in props.UnicastAddresses)
                if (IsPrivate(item.Address)) list.Add(new(item.Address, nic.Name, gateway));
        }
        return list.OrderByDescending(l => l.Gateway).ThenBy(l => l.Name).DistinctBy(l => l.Address).ToList();
    }
}

using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace BeamDeck.Desktop.Services;

public static class NetworkHelper
{
    public static List<string> GetLocalIPv4Addresses()
    {
        var addresses = new List<string>();

        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up)
                continue;

            if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                continue;

            var props = ni.GetIPProperties();
            foreach (var ua in props.UnicastAddresses)
            {
                if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address))
                {
                    addresses.Add(ua.Address.ToString());
                }
            }
        }

        if (addresses.Count == 0)
            addresses.Add("127.0.0.1");

        return addresses;
    }
}

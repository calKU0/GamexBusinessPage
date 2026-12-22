using System.Net;
using System.Net.Sockets;

namespace GamexBusinessPage.Services.Security;

/// <summary>What the per-visitor limits count by.</summary>
public static class ClientAddress
{
    /// <summary>
    /// The IPv4 address, or the first 64 bits of an IPv6 one. A single IPv6
    /// connection gets at least a /64, so counting whole addresses would let one
    /// visitor start over with a new address each time.
    /// </summary>
    public static string LimitKey(IPAddress? address)
    {
        if (address is null)
        {
            return "unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? new IPAddress([.. address.GetAddressBytes().Take(8), .. new byte[8]]) + "/64"
            : address.ToString();
    }
}

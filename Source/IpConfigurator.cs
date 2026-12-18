using System;
using System.Diagnostics;
using System.Net;

namespace ChainView;

/// <summary>
/// Sets static IP addresses or switches a NIC to DHCP.
/// Windows uses netsh (requires elevation).
/// Linux uses the ip command (requires root or CAP_NET_ADMIN).
/// </summary>
public static class IpConfigurator
{
    /// <summary>
    /// Set a static IPv4 address on the given interface.
    /// </summary>
    /// <param name="iface">Interface name (DevName), e.g. "Ethernet" or "eth0".</param>
    /// <param name="ip">IPv4 address, e.g. "192.168.1.10".</param>
    /// <param name="mask">Subnet mask, e.g. "255.255.255.0".</param>
    /// <param name="gateway">Optional default gateway.</param>
    public static void SetStaticIp(string iface, string ip, string mask, string? gateway = null)
    {
        if (string.IsNullOrWhiteSpace(iface)) throw new ArgumentException("Interface name required.", nameof(iface));
        if (!IPAddress.TryParse(ip, out _)) throw new ArgumentException("Invalid IP address.", nameof(ip));
        if (!IPAddress.TryParse(mask, out _)) throw new ArgumentException("Invalid subnet mask.", nameof(mask));

        if (OperatingSystem.IsWindows())
        {
            var args = gateway == null
                ? $"interface ip set address name=\"{iface}\" static {ip} {mask}"
                : $"interface ip set address name=\"{iface}\" static {ip} {mask} {gateway}";
            RunElevated("netsh", args);
        }
        else if (OperatingSystem.IsLinux())
        {
            var prefix = MaskToPrefix(mask);
            Run("ip", $"addr flush dev {iface}");
            Run("ip", $"addr add {ip}/{prefix} dev {iface}");
            if (!string.IsNullOrWhiteSpace(gateway))
                Run("ip", $"route add default via {gateway} dev {iface}");
        }
        else
        {
            throw new PlatformNotSupportedException("SetStaticIp is only supported on Windows and Linux.");
        }
    }

    /// <summary>
    /// Switch the interface to DHCP.
    /// </summary>
    public static void SetDhcp(string iface)
    {
        if (string.IsNullOrWhiteSpace(iface)) throw new ArgumentException("Interface name required.", nameof(iface));

        if (OperatingSystem.IsWindows())
        {
            RunElevated("netsh", $"interface ip set address name=\"{iface}\" dhcp");
            RunElevated("netsh", $"interface ip set dns name=\"{iface}\" dhcp");
        }
        else if (OperatingSystem.IsLinux())
        {
            // Prefer NetworkManager if present, otherwise dhclient
            if (CommandExists("nmcli"))
            {
                // Best-effort: modify the active connection for this device
                Run("nmcli", $"device modify {iface} ipv4.method auto");
                Run("nmcli", $"device reapply {iface}");
            }
            else
            {
                Run("dhclient", iface);
            }
        }
        else
        {
            throw new PlatformNotSupportedException("SetDhcp is only supported on Windows and Linux.");
        }
    }

    /// <summary>
    /// Convert a dotted subnet mask to a prefix length (e.g. 255.255.255.0 → 24).
    /// </summary>
    public static int MaskToPrefix(string mask)
    {
        if (!IPAddress.TryParse(mask, out var addr))
            throw new ArgumentException("Invalid subnet mask.", nameof(mask));

        var bytes = addr.GetAddressBytes();
        int bits = 0;
        foreach (var b in bytes)
        {
            for (int i = 7; i >= 0; i--)
            {
                if ((b & (1 << i)) != 0) bits++;
                else return bits;
            }
        }
        return bits;
    }

    private static void RunElevated(string fileName, string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = true,
            Verb = "runas",
            CreateNoWindow = true
        };
        using var p = Process.Start(psi);
        p?.WaitForExit();
    }

    private static void Run(string fileName, string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        using var p = Process.Start(psi);
        p?.WaitForExit();
    }

    private static bool CommandExists(string command)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "which",
                Arguments = command,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            p?.WaitForExit();
            return p?.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
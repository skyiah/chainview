using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
#if WINDOWS
using System.Management;
#endif

namespace ChainView;

#if WINDOWS
using System.Management;
#endif


/// <summary>
/// Explores serial ports and Ethernet NICs, applies physical layout index mapping,
/// and returns consistently sorted arrays for human operators.
/// </summary>
public static class IoExplorer
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>
    /// Load layout mapping: StableId -> LayoutIndex (physical position, 0-based).
    /// File format: { "serial:usb:0403:6001:A12345": 0, "nic:001122334455": 0, ... }
    /// </summary>
    public static Dictionary<string, int> LoadLayoutMapping(string path)
    {
        if (!File.Exists(path)) return new();
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<Dictionary<string, int>>(json) ?? new();
    }

    public static void SaveLayoutMapping(string path, Dictionary<string, int> mapping)
    {
        File.WriteAllText(path, JsonSerializer.Serialize(mapping, JsonOptions));
    }

    public static List<IoResource> GetSerialPorts(Dictionary<string, int>? layout = null)
    {
        layout ??= new();
        var list = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? EnumerateSerialWindows()
            : EnumerateSerialLinux();

        ApplyLayout(list, layout);
        return list.OrderBy(r => r.LayoutIndex).ThenBy(r => r.StableId).ToList();
    }

    public static List<IoResource> GetEthernetNics(Dictionary<string, int>? layout = null)
    {
        layout ??= new();
        var list = EnumerateNics();
        ApplyLayout(list, layout);
        return list.OrderBy(r => r.LayoutIndex).ThenBy(r => r.StableId).ToList();
    }

    private static void ApplyLayout(List<IoResource> resources, Dictionary<string, int> layout)
    {
        foreach (var r in resources)
        {
            if (layout.TryGetValue(r.StableId, out var idx))
                r.LayoutIndex = idx;
        }
    }

    // ---------- Ethernet NICs (cross-platform) ----------
    private static List<IoResource> EnumerateNics()
    {
        var result = new List<IoResource>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                continue;

            // Exclude USB-converted NICs
            if (IsUsbNic(nic))
                continue;

            var mac = nic.GetPhysicalAddress();
            if (mac == null || mac.GetAddressBytes().Length == 0)
                continue;

            var macHex = string.Concat(mac.GetAddressBytes().Select(b => b.ToString("x2")));
            var stableId = "nic:" + macHex;
            var formattedMac = string.Join(":", mac.GetAddressBytes().Select(b => b.ToString("X2")));

            result.Add(new IoResource
            {
                StableId = stableId,
                Type = "ethernet",
                DevName = nic.Name,
                DisplayLabel = $"{nic.Name} – {nic.Description} ({formattedMac})",
                Properties =
                {
                    ["mac"] = macHex,
                    ["description"] = nic.Description,
                    ["type"] = nic.NetworkInterfaceType.ToString(),
                    ["status"] = nic.OperationalStatus.ToString()
                }
            });
        }
        return result;
    }

    // ---------- Serial – Windows ----------
#if WINDOWS
        private static List<IoResource> EnumerateSerialWindows()
        {
            var result = new List<IoResource>();
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_PnPEntity WHERE ClassGuid=\"{4d36e978-e325-11ce-bfc1-08002be10318}\"");

                foreach (ManagementObject mo in searcher.Get())
                {
                    var name = mo["Name"]?.ToString() ?? "";
                    var deviceId = mo["DeviceID"]?.ToString() ?? "";
                    var caption = mo["Caption"]?.ToString() ?? name;

                    // Exclude USB-converted serial ports
                    if (deviceId.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase) ||
                        deviceId.StartsWith("FTDIBUS\\", StringComparison.OrdinalIgnoreCase) ||
                        deviceId.Contains("VID_", StringComparison.OrdinalIgnoreCase))
                        continue;

                    // Extract COM number from name, e.g. "USB Serial Port (COM5)"
                    var comMatch = Regex.Match(name, @"\(COM(\d+)\)", RegexOptions.IgnoreCase);
                    if (!comMatch.Success) continue;
                    var platformName = "COM" + comMatch.Groups[1].Value;

                    var stableId = BuildSerialStableId(deviceId);
                    var props = new Dictionary<string, string>
                    {
                        ["deviceId"] = deviceId,
                        ["caption"] = caption
                    };

                    // Try to extract VID/PID/SN
                    var usb = Regex.Match(deviceId, @"VID_([0-9A-F]{4}).*PID_([0-9A-F]{4}).*\\([^\\]+)$", RegexOptions.IgnoreCase);
                    if (usb.Success)
                    {
                        props["vid"] = usb.Groups[1].Value.ToUpper();
                        props["pid"] = usb.Groups[2].Value.ToUpper();
                        props["sn"] = usb.Groups[3].Value;
                    }

                    result.Add(new IoResource
                    {
                        StableId = stableId,
                        Type = "serial",
                        PlatformName = platformName,
                        DisplayLabel = $"{platformName} – {caption}",
                        Properties = props
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Windows serial enum failed: {ex.Message}");
            }
            return result;
        }
#else
    private static List<IoResource> EnumerateSerialWindows() => new();
#endif

    private static string BuildSerialStableId(string deviceId)
    {
        // Prefer USB VID/PID/SN form
        var m = Regex.Match(deviceId, @"VID_([0-9A-F]{4}).*?PID_([0-9A-F]{4}).*?\\([^\\]+)$", RegexOptions.IgnoreCase);
        if (m.Success)
            return $"serial:usb:{m.Groups[1].Value.ToUpper()}:{m.Groups[2].Value.ToUpper()}:{m.Groups[3].Value}";

        // Fallback: normalized device ID
        return "serial:pnp:" + deviceId.Replace('\\', '_').Replace('&', '_');
    }

    // ---------- Serial – Linux / Debian ----------
    private static List<IoResource> EnumerateSerialLinux()
    {
        var result = new List<IoResource>();
        const string byIdDir = "/dev/serial/by-id";
        const string byPathDir = "/dev/serial/by-path";

        // Prefer by-id (stable across reboots)
        if (Directory.Exists(byIdDir))
        {
            foreach (var link in Directory.GetFiles(byIdDir))
            {
                try
                {
                    var platformName = Path.GetFileName(link); // or resolve symlink
                    var target = ResolveSymlink(link);
                    var linkName = Path.GetFileName(link);

                    // Exclude USB-converted serial ports (by-id names start with usb-)
                    if (linkName.StartsWith("usb-", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var stableId = "serial:byid:" + linkName;
                    var label = linkName;

                    var props = new Dictionary<string, string> { ["by-id"] = link };
                    if (!string.IsNullOrEmpty(target))
                        props["target"] = target;

                    // Try to enrich with sysfs VID/PID/SN
                    EnrichFromSysfs(target ?? platformName, props);

                    result.Add(new IoResource
                    {
                        StableId = stableId,
                        Type = "serial",
                        DevName = target ?? ("/dev/" + platformName),
                        DisplayLabel = label,
                        Properties = props
                    });
                }
                catch
                {
                    /* ignore broken links */
                }
            }
        }

        // Only include native/onboard ports (exclude USB ttyUSB* / ttyACM*)
        var plainPorts = Directory.GetFiles("/dev", "tty*")
            .Where(p => p.Contains("ttyS") || p.Contains("ttyAMA"))
            .Select(Path.GetFileName)
            .Where(n => n != null)
            .ToList();

        foreach (var name in plainPorts!)
        {
            var full = "/dev/" + name;
            if (result.Any(r => r.DevName == full || r.Properties.ContainsValue(full)))
                continue;

            var stableId = "serial:onboard:" + name;
            var props = new Dictionary<string, string>();
            EnrichFromSysfs(full, props);

            result.Add(new IoResource
            {
                StableId = stableId,
                Type = "serial",
                DevName = full,
                DisplayLabel = name,
                Properties = props
            });
        }

        return result;
    }

    private static string? ResolveSymlink(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (info.LinkTarget != null)
                return info.LinkTarget.StartsWith('/') ? info.LinkTarget : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, info.LinkTarget));
        }
        catch
        {
        }
        return null;
    }

    private static void EnrichFromSysfs(string? ttyPath, Dictionary<string, string> props)
    {
        if (string.IsNullOrEmpty(ttyPath)) return;
        var name = Path.GetFileName(ttyPath);
        var sysBase = $"/sys/class/tty/{name}/device";
        if (!Directory.Exists(sysBase)) return;

        // Walk up to find idVendor / idProduct / serial
        var dir = sysBase;
        for (int i = 0; i < 5 && Directory.Exists(dir); i++)
        {
            TryRead(Path.Combine(dir, "idVendor"), "vid", props);
            TryRead(Path.Combine(dir, "idProduct"), "pid", props);
            TryRead(Path.Combine(dir, "serial"), "sn", props);
            TryRead(Path.Combine(dir, "product"), "product", props);
            TryRead(Path.Combine(dir, "manufacturer"), "manufacturer", props);
            dir = Path.GetDirectoryName(dir) ?? "";
        }
    }

    private static bool IsUsbNic(NetworkInterface nic)
    {
        // Description-based heuristic (works on both OS)
        if (nic.Description.Contains("USB", StringComparison.OrdinalIgnoreCase))
            return true;

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            // Check sysfs: if device subsystem is usb
            var sysPath = $"/sys/class/net/{nic.Name}/device";
            if (Directory.Exists(sysPath))
            {
                var subsystem = Path.Combine(sysPath, "subsystem");
                if (Directory.Exists(subsystem))
                {
                    var target = ResolveSymlink(subsystem);
                    if (target != null && target.Contains("/usb", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
        }

#if WINDOWS
            // Windows: optional deeper check via WMI if needed (omitted for simplicity)
#endif
        return false;
    }

    private static void TryRead(string path, string key, Dictionary<string, string> props)
    {
        if (File.Exists(path) && !props.ContainsKey(key))
        {
            var val = File.ReadAllText(path).Trim();
            if (!string.IsNullOrEmpty(val))
                props[key] = val.ToUpperInvariant();
        }
    }
}
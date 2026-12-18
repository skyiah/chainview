using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
#if WINDOWS
using Microsoft.Win32;
#endif

namespace ChainView;

/// <summary>
/// Explores serial ports and Ethernet NICs (both USB and onboard),
/// applies physical/visual layout mapping, and returns consistently sorted lists.
/// </summary>
public static class IoExplorer
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>
    /// Load layout mapping: StableId -> LayoutIndex (physical/visual position, 0-based).
    /// File format: { "serial:usb:0403:6001:A12345": 0, "nic:001122334455": 1, ... }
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

    public static List<IoPort> GetSerialPorts(Dictionary<string, int>? layout = null)
    {
        layout ??= new();
        var list = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? EnumerateSerialWindows()
            : EnumerateSerialLinux();

        ApplyLayout(list, layout);
        return SortPorts(list);
    }

    public static List<IoPort> GetEthernetNics(Dictionary<string, int>? layout = null)
    {
        layout ??= new();
        var list = EnumerateNics();
        ApplyLayout(list, layout);
        return SortPorts(list);
    }

    /// <summary>
    /// Combined view of all communication ports (serial + ethernet + empty USB connectors),
    /// sorted for the operator. Empty USB connectors keep the total count relatively fixed.
    /// </summary>
    public static List<IoPort> GetAllPorts(Dictionary<string, int>? layout = null)
    {
        layout ??= new();
        var all = new List<IoPort>();
        all.AddRange(GetSerialPorts(layout));
        all.AddRange(GetEthernetNics(layout));
        all.AddRange(GetUsbConnectors(layout));
        return SortPorts(all);
    }

    /// <summary>
    /// Assumed number of physical USB connectors when the OS cannot report them
    /// (Windows) or when the caller wants to force a fixed count (Linux).
    /// Default is 4. Set to 0 to use pure detection on Linux.
    /// </summary>
    public static int AssumedUsbPortCount { get; set; } = 4;

    /// <summary>
    /// Enumerate USB connectors (both occupied and empty).
    /// On Windows, SetupAPI is used to read LocationInformation (Port_#xxxx.Hub_#xxxx)
    /// so each connector is identifiable and attached devices are recorded on it.
    /// Empty ports are padded up to AssumedUsbPortCount when the OS does not report them.
    /// On Linux the detected ports are used; if AssumedUsbPortCount > 0 the list
    /// is padded or truncated to that count.
    /// Empty connectors appear as Type="usb-port" with IsEmpty=true.
    /// </summary>
    public static List<IoPort> GetUsbConnectors(Dictionary<string, int>? layout = null)
    {
        layout ??= new();
        var list = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? EnumerateUsbConnectorsWindows()
            : EnumerateUsbConnectorsLinux();

        ApplyLayout(list, layout);
        return SortPorts(list);
    }

    private static List<IoPort> SortPorts(List<IoPort> ports) =>
        ports.OrderBy(p => p.LayoutIndex)
             .ThenBy(p => p.NaturalOrder)
             .ThenBy(p => p.Type)
             .ThenBy(p => p.StableId)
             .ToList();

    private static void ApplyLayout(List<IoPort> resources, Dictionary<string, int> layout)
    {
        foreach (var r in resources)
        {
            if (layout.TryGetValue(r.StableId, out var idx))
                r.LayoutIndex = idx;
        }
    }

    // ---------- Ethernet NICs (cross-platform, USB + onboard) ----------
    private static List<IoPort> EnumerateNics()
    {
        var result = new List<IoPort>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                continue;

            // Skip virtual / software adapters (Wi-Fi Direct, Hyper-V, VMware, etc.)
            if (IsVirtualNic(nic))
                continue;

            // USB-attached NICs are reported via GetUsbConnectors(), not here.
            if (IsUsbNic(nic))
                continue;

            var mac = nic.GetPhysicalAddress();
            if (mac == null || mac.GetAddressBytes().Length == 0)
                continue;

            var macHex = string.Concat(mac.GetAddressBytes().Select(b => b.ToString("x2")));
            var stableId = "nic:" + macHex;
            var formattedMac = string.Join(":", mac.GetAddressBytes().Select(b => b.ToString("X2")));

            var bus = ClassifyNicBus(nic);

            // Natural order by name index
            var natural = ExtractTrailingNumber(nic.Name);

            // Collect unicast IP addresses – these are the programming endpoints
            // for Modbus TCP, MQTT, raw TCP, etc.
            var ipProps = nic.GetIPProperties();
            var ipv4 = new List<string>();
            var ipv6 = new List<string>();
            foreach (var ua in ipProps.UnicastAddresses)
            {
                var ip = ua.Address;
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    ipv4.Add(ip.ToString());
                else if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
                    ipv6.Add(ip.ToString());
            }

            var props = new Dictionary<string, string>
            {
                ["mac"] = macHex,
                ["description"] = nic.Description,
                ["type"] = nic.NetworkInterfaceType.ToString(),
                ["status"] = nic.OperationalStatus.ToString(),
                ["bus"] = bus
            };
            if (ipv4.Count > 0)
            {
                props["ipv4"] = string.Join(",", ipv4);
                props["endpoint"] = ipv4[0]; // primary programming endpoint
            }
            if (ipv6.Count > 0)
                props["ipv6"] = string.Join(",", ipv6);

            result.Add(new IoPort
            {
                StableId = stableId,
                Type = "ethernet",
                Bus = bus,
                DevName = nic.Name,
                DisplayLabel = ipv4.Count > 0
                    ? $"{nic.Name} – {nic.Description} ({formattedMac}) [{string.Join(", ", ipv4)}]"
                    : $"{nic.Name} – {nic.Description} ({formattedMac})",
                NaturalOrder = natural,
                Properties = props
            });
        }
        return result;
    }

    /// <summary>
    /// Detect software/virtual NICs that are not physical ports.
    /// Examples: Microsoft Wi-Fi Direct Virtual Adapter, Hyper-V, VMware, VirtualBox, TAP, VPN.
    /// </summary>
    private static bool IsVirtualNic(NetworkInterface nic)
    {
        var desc = nic.Description ?? "";
        var name = nic.Name ?? "";

        // Common virtual adapter signatures
        string[] virtualKeywords =
        {
            "Virtual",
            "Wi-Fi Direct",
            "WiFi Direct",
            "Hyper-V",
            "HyperV",
            "VMware",
            "VirtualBox",
            "VBox",
            "TAP-Windows",
            "TAP Adapter",
            "VPN",
            "Pseudo",
            "Loopback",
            "Bluetooth",
            "WAN Miniport",
            "Kernel Debug",
            "Remote NDIS",
            "Microsoft Hosted Network"
        };

        foreach (var kw in virtualKeywords)
        {
            if (desc.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                name.Contains(kw, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Windows "Local Area Connection* N" is typically a Wi-Fi Direct virtual adapter
        if (name.StartsWith("Local Area Connection*", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    private static string ClassifyNicBus(NetworkInterface nic)
    {
        // Heuristic: most non-USB NICs on industrial boards are PCI/PCIe or onboard
        if (nic.Description.Contains("Wireless", StringComparison.OrdinalIgnoreCase) ||
            nic.Description.Contains("Wi-Fi", StringComparison.OrdinalIgnoreCase))
            return "wireless";

        return "onboard";
    }

    // ---------- Serial – Windows (USB + onboard) via Registry ----------
#if WINDOWS
    private static List<IoPort> EnumerateSerialWindows()
    {
        var result = new List<IoPort>();
        try
        {
            // COM name -> device instance path
            using var serialComm = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM");
            if (serialComm == null) return result;

            foreach (var valueName in serialComm.GetValueNames())
            {
                var comName = serialComm.GetValue(valueName)?.ToString() ?? "";
                if (!comName.StartsWith("COM", StringComparison.OrdinalIgnoreCase)) continue;

                var comMatch = Regex.Match(comName, @"COM(\d+)", RegexOptions.IgnoreCase);
                if (!comMatch.Success) continue;
                var comNumber = int.Parse(comMatch.Groups[1].Value);

                // Reliable USB detection: look up the COM port's device instance ID.
                // Many adapters (CH340, CP210x, Prolific, etc.) appear as \Device\SerialN
                // with no "USB" or "FTDI" in the SERIALCOMM value name.
                if (IsUsbSerialPort(comName))
                    continue;

                string deviceId = valueName;
                var props = new Dictionary<string, string>
                {
                    ["devicePath"] = valueName,
                    ["bus"] = "onboard"
                };

                var stableId = BuildSerialStableId(deviceId, false, comName);
                var natural = comNumber;

                result.Add(new IoPort
                {
                    StableId = stableId,
                    Type = "serial",
                    Bus = "onboard",
                    DevName = comName,
                    DisplayLabel = $"{comName} – Onboard Serial",
                    NaturalOrder = natural,
                    Properties = props
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Windows serial enum failed: {ex.Message}");
        }
        return result;
    }

    /// <summary>
    /// Returns true if the given COM port is attached via USB.
    /// Checks the device instance ID (USB\, FTDIBUS\, etc.) via SetupAPI,
    /// then falls back to the USB device registry.
    /// </summary>
    private static bool IsUsbSerialPort(string comName)
    {
        // 1. SetupAPI: Ports class, match friendly name containing (COMx), check instance ID
        try
        {
            var portsGuid = new Guid("4D36E978-E325-11CE-BFC1-08002BE10318");
            var h = SetupDiGetClassDevs(ref portsGuid, null, IntPtr.Zero, DIGCF_PRESENT);
            if (h != IntPtr.Zero && h != new IntPtr(-1))
            {
                try
                {
                    var data = new SP_DEVINFO_DATA { cbSize = Marshal.SizeOf<SP_DEVINFO_DATA>() };
                    for (int i = 0; SetupDiEnumDeviceInfo(h, i, ref data); i++)
                    {
                        var friendly = GetDeviceProperty(h, ref data, SPDRP_FRIENDLYNAME) ?? "";
                        if (!friendly.Contains($"({comName})", StringComparison.OrdinalIgnoreCase) &&
                            !friendly.Contains(comName, StringComparison.OrdinalIgnoreCase))
                            continue;

                        var instanceId = GetDeviceInstanceId(h, ref data) ?? "";
                        if (instanceId.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase) ||
                            instanceId.StartsWith("FTDIBUS\\", StringComparison.OrdinalIgnoreCase) ||
                            instanceId.Contains("VID_", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
                finally
                {
                    SetupDiDestroyDeviceInfoList(h);
                }
            }
        }
        catch
        {
            /* fall through to registry */
        }

        // 2. Registry fallback: Enum\USB and Enum\FTDIBUS
        if (FindComInUsbRegistry(comName))
            return true;

        return false;
    }

    private static bool FindComInUsbRegistry(string comName)
    {
        string[] roots = { @"SYSTEM\CurrentControlSet\Enum\USB", @"SYSTEM\CurrentControlSet\Enum\FTDIBUS" };
        foreach (var root in roots)
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(root);
                if (key == null) continue;
                if (SearchRegistryForComPort(key, comName))
                    return true;
            }
            catch
            {
                /* ignore */
            }
        }
        return false;
    }

    private static bool SearchRegistryForComPort(Microsoft.Win32.RegistryKey key, string comName)
    {
        try
        {
            // Check Device Parameters\PortName at this level
            using var paramsKey = key.OpenSubKey("Device Parameters");
            var portName = paramsKey?.GetValue("PortName")?.ToString();
            if (string.Equals(portName, comName, StringComparison.OrdinalIgnoreCase))
                return true;

            // Recurse into subkeys (limited depth via call stack; USB trees are shallow)
            foreach (var sub in key.GetSubKeyNames())
            {
                using var child = key.OpenSubKey(sub);
                if (child != null && SearchRegistryForComPort(child, comName))
                    return true;
            }
        }
        catch
        {
            /* ignore */
        }
        return false;
    }

    private static void TryEnrichUsbSerialFromRegistry(string comName, Dictionary<string, string> props, ref string deviceId)
    {
        try
        {
            using var usb = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB");
            if (usb == null) return;

            foreach (var vidPid in usb.GetSubKeyNames())
            {
                if (!vidPid.Contains("VID_", StringComparison.OrdinalIgnoreCase)) continue;
                using var vidKey = usb.OpenSubKey(vidPid);
                if (vidKey == null) continue;

                foreach (var instance in vidKey.GetSubKeyNames())
                {
                    using var instKey = vidKey.OpenSubKey(instance);
                    if (instKey == null) continue;

                    using var paramsKey = instKey.OpenSubKey("Device Parameters");
                    var portName = paramsKey?.GetValue("PortName")?.ToString();
                    if (!string.Equals(portName, comName, StringComparison.OrdinalIgnoreCase)) continue;

                    deviceId = $@"USB\{vidPid}\{instance}";
                    props["deviceId"] = deviceId;

                    var m = Regex.Match(vidPid, @"VID_([0-9A-F]{4}).*?PID_([0-9A-F]{4})", RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        props["vid"] = m.Groups[1].Value.ToUpper();
                        props["pid"] = m.Groups[2].Value.ToUpper();
                    }
                    props["sn"] = instance;
                    return;
                }
            }
        }
        catch
        {
            /* ignore registry access issues */
        }
    }
#else
    private static List<IoPort> EnumerateSerialWindows() => new();
#endif

    private static string BuildSerialStableId(string deviceId, bool isUsb, string fallbackName)
    {
        if (isUsb)
        {
            var m = Regex.Match(deviceId,
                @"VID_([0-9A-F]{4}).*?PID_([0-9A-F]{4}).*?\\([^\\]+)$",
                RegexOptions.IgnoreCase);
            if (m.Success)
                return $"serial:usb:{m.Groups[1].Value.ToUpper()}:{m.Groups[2].Value.ToUpper()}:{m.Groups[3].Value}";
        }

        // Onboard or USB without serial number: normalized device ID
        var normalized = deviceId.Replace('\\', '_').Replace('&', '_').Replace(' ', '_');
        return isUsb
            ? "serial:usb:" + normalized
            : "serial:onboard:" + normalized;
    }

    // ---------- Serial – Linux / Debian (USB + onboard) ----------
    private static List<IoPort> EnumerateSerialLinux()
    {
        var result = new List<IoPort>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. Prefer /dev/serial/by-id (stable, includes both USB and some onboard)
        const string byIdDir = "/dev/serial/by-id";
        if (Directory.Exists(byIdDir))
        {
            foreach (var link in Directory.GetFiles(byIdDir))
            {
                try
                {
                    var linkName = Path.GetFileName(link);
                    var target = ResolveSymlink(link);
                    var devName = target ?? ("/dev/" + linkName);

                    if (!seen.Add(devName)) continue;

                    var isUsb = linkName.StartsWith("usb-", StringComparison.OrdinalIgnoreCase);

                    // USB-attached serial ports are reported via GetUsbConnectors(), not here.
                    if (isUsb)
                        continue;

                    var bus = "onboard";
                    var stableId = "serial:byid:" + linkName;

                    var props = new Dictionary<string, string>
                    {
                        ["by-id"] = link,
                        ["bus"] = bus
                    };
                    if (!string.IsNullOrEmpty(target))
                        props["target"] = target;

                    EnrichFromSysfs(devName, props);

                    var natural = ExtractTrailingNumber(devName);

                    result.Add(new IoPort
                    {
                        StableId = stableId,
                        Type = "serial",
                        Bus = bus,
                        DevName = devName,
                        DisplayLabel = linkName,
                        NaturalOrder = natural,
                        Properties = props
                    });
                }
                catch
                {
                    /* ignore broken links */
                }
            }
        }

        // 2. Also scan /dev/serial/by-path for USB topology order hints
        const string byPathDir = "/dev/serial/by-path";
        var pathOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(byPathDir))
        {
            var paths = Directory.GetFiles(byPathDir).OrderBy(p => p).ToArray();
            for (int i = 0; i < paths.Length; i++)
            {
                var target = ResolveSymlink(paths[i]);
                if (!string.IsNullOrEmpty(target))
                    pathOrder[target] = i;
            }
        }

        // Apply path-based natural order when available
        foreach (var port in result)
        {
            if (pathOrder.TryGetValue(port.DevName, out var order))
                port.NaturalOrder = order + (port.IsUsb ? 1000 : 0);
        }

        // 3. Onboard ports that may not appear in by-id (ttyS*, ttyAMA*, ttyRPMSG*, etc.)
        var onboardPatterns = new[] { "ttyS", "ttyAMA", "ttyRPMSG", "ttyO", "ttySTM" };
        var plainPorts = Directory.GetFiles("/dev", "tty*")
            .Where(p => onboardPatterns.Any(pat => Path.GetFileName(p)?.StartsWith(pat) == true))
            .Select(Path.GetFileName)
            .Where(n => n != null)
            .ToList();

        foreach (var name in plainPorts!)
        {
            var full = "/dev/" + name;
            if (seen.Contains(full)) continue;
            seen.Add(full);

            var props = new Dictionary<string, string> { ["bus"] = "onboard" };
            EnrichFromSysfs(full, props);

            var natural = ExtractTrailingNumber(name!);

            result.Add(new IoPort
            {
                StableId = "serial:onboard:" + name,
                Type = "serial",
                Bus = "onboard",
                DevName = full,
                DisplayLabel = name!,
                NaturalOrder = natural,
                Properties = props
            });
        }

        return result;
    }

    private static int ExtractTrailingNumber(string? name)
    {
        if (string.IsNullOrEmpty(name)) return int.MaxValue;
        var m = Regex.Match(name, @"(\d+)$");
        return m.Success && int.TryParse(m.Groups[1].Value, out var n) ? n : int.MaxValue;
    }

    private static string? ResolveSymlink(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (info.LinkTarget != null)
                return info.LinkTarget.StartsWith('/')
                    ? info.LinkTarget
                    : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, info.LinkTarget));
        }
        catch
        {
            /* ignore */
        }
        return null;
    }

    private static void EnrichFromSysfs(string? ttyPath, Dictionary<string, string> props)
    {
        if (string.IsNullOrEmpty(ttyPath)) return;
        var name = Path.GetFileName(ttyPath);
        var sysBase = $"/sys/class/tty/{name}/device";
        if (!Directory.Exists(sysBase)) return;

        // Walk up to find idVendor / idProduct / serial / product
        var dir = sysBase;
        for (int i = 0; i < 6 && Directory.Exists(dir); i++)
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
        if (nic.Description.Contains("USB", StringComparison.OrdinalIgnoreCase))
            return true;

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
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

                // Also check if any parent is a USB device
                var deviceLink = Path.Combine(sysPath, "device");
                if (File.Exists(deviceLink) || Directory.Exists(deviceLink))
                {
                    var real = ResolveSymlink(deviceLink) ?? deviceLink;
                    if (real.Contains("/usb", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
        }

#if WINDOWS
        // Optional deeper WMI check can be added later if needed
#endif
        return false;
    }

    private static void TryRead(string path, string key, Dictionary<string, string> props)
    {
        if (File.Exists(path) && !props.ContainsKey(key))
        {
            try
            {
                var val = File.ReadAllText(path).Trim();
                if (!string.IsNullOrEmpty(val))
                    props[key] = val.ToUpperInvariant();
            }
            catch
            {
                /* ignore read errors */
            }
        }
    }

    // ---------- USB Connectors (empty + occupied) ----------

    /// <summary>
    /// Linux: walk /sys/bus/usb/devices and look for hub port directories.
    /// Port directories contain a "state" file (newer kernels) or can be inferred
    /// by presence of a device symlink.
    /// </summary>
    private static List<IoPort> EnumerateUsbConnectorsLinux()
    {
        var result = new List<IoPort>();
        const string usbDevices = "/sys/bus/usb/devices";
        if (!Directory.Exists(usbDevices))
            return result;

        try
        {
            foreach (var entry in Directory.GetDirectories(usbDevices))
            {
                var name = Path.GetFileName(entry);
                // Look for hub interfaces that expose ports: e.g. 1-0:1.0, 2-1:1.0
                if (!name.Contains(':')) continue;

                var portDirs = Directory.GetDirectories(entry, "port*");
                foreach (var portDir in portDirs)
                {
                    var portName = Path.GetFileName(portDir); // port1, port2, ...
                    var portNumMatch = Regex.Match(portName, @"port(\d+)");
                    if (!portNumMatch.Success) continue;
                    var portNum = int.Parse(portNumMatch.Groups[1].Value);

                    // Topology path used as stable identity
                    var topology = $"{name}/{portName}";
                    var stableId = "usb-port:" + topology.Replace('/', '-');

                    var state = "unknown";
                    var stateFile = Path.Combine(portDir, "state");
                    if (File.Exists(stateFile))
                    {
                        state = File.ReadAllText(stateFile).Trim().ToLowerInvariant();
                    }

                    // "not-attached" or missing device means empty
                    var isEmpty = state == "not-attached" ||
                                  state == "disconnected" ||
                                  !Directory.Exists(Path.Combine(portDir, "device"));

                    // Also check connect_type if present
                    var connectType = "";
                    var ctFile = Path.Combine(portDir, "connect_type");
                    if (File.Exists(ctFile))
                        connectType = File.ReadAllText(ctFile).Trim();

                    var props = new Dictionary<string, string>
                    {
                        ["topology"] = topology,
                        ["port"] = portNum.ToString(),
                        ["state"] = state,
                        ["connect_type"] = connectType,
                        ["bus"] = "usb"
                    };

                    result.Add(new IoPort
                    {
                        StableId = stableId,
                        Type = "usb-port",
                        Bus = "usb",
                        IsEmpty = isEmpty,
                        DevName = isEmpty ? "" : topology,
                        DisplayLabel = isEmpty
                            ? $"USB Port {topology} (empty)"
                            : $"USB Port {topology}",
                        NaturalOrder = 2000 + portNum,
                        Properties = props
                    });
                }
            }
        }
        catch
        {
            /* ignore permission or missing sysfs issues */
        }

        // If a fixed count is requested, pad or truncate to that size
        if (AssumedUsbPortCount > 0)
        {
            if (result.Count > AssumedUsbPortCount)
                result = result.Take(AssumedUsbPortCount).ToList();
            else
            {
                for (int i = result.Count + 1; i <= AssumedUsbPortCount; i++)
                {
                    result.Add(new IoPort
                    {
                        StableId = $"usb-port:linux:pad{i}",
                        Type = "usb-port",
                        Bus = "usb",
                        IsEmpty = true,
                        DevName = "",
                        DisplayLabel = $"USB Port {i} (empty)",
                        NaturalOrder = 2000 + i,
                        Properties = new Dictionary<string, string>
                        {
                            ["port"] = i.ToString(),
                            ["source"] = "padded",
                            ["bus"] = "usb"
                        }
                    });
                }
            }
        }

        return result;
    }

#if WINDOWS
    /// <summary>
    /// Windows: use SetupAPI to enumerate USB devices and their LocationInformation
    /// (Port_#xxxx.Hub_#xxxx). Each connector gets a stable ID of the form
    /// usb-port:hub{N}:port{M}. Attached devices are recorded on the connector
    /// so the caller can see which connector holds which device.
    /// Empty ports are padded up to AssumedUsbPortCount when the OS does not
    /// report them.
    /// </summary>
    private static List<IoPort> EnumerateUsbConnectorsWindows()
    {
        var connectors = new Dictionary<string, IoPort>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // Enumerate all present USB devices
            var usbGuid = Guid.Empty; // all classes
            var h = SetupDiGetClassDevs(ref usbGuid, "USB", IntPtr.Zero,
                DIGCF_PRESENT | DIGCF_ALLCLASSES);

            if (h != IntPtr.Zero && h != new IntPtr(-1))
            {
                try
                {
                    var data = new SP_DEVINFO_DATA { cbSize = Marshal.SizeOf<SP_DEVINFO_DATA>() };
                    for (int i = 0; SetupDiEnumDeviceInfo(h, i, ref data); i++)
                    {
                        var loc = GetDeviceProperty(h, ref data, SPDRP_LOCATION_INFORMATION);
                        if (string.IsNullOrEmpty(loc)) continue;

                        var m = Regex.Match(loc, @"Port_#(\d+)\.Hub_#(\d+)", RegexOptions.IgnoreCase);
                        if (!m.Success) continue;

                        var portNum = int.Parse(m.Groups[1].Value);
                        var hubNum = int.Parse(m.Groups[2].Value);
                        var key = $"hub{hubNum}:port{portNum}";
                        var stableId = "usb-port:" + key;

                        var desc = GetDeviceProperty(h, ref data, SPDRP_DEVICEDESC) ?? "";
                        var friendly = GetDeviceProperty(h, ref data, SPDRP_FRIENDLYNAME) ?? desc;
                        var instanceId = GetDeviceInstanceId(h, ref data) ?? "";
                        var deviceClass = ClassifyUsbDevice(desc, friendly, instanceId);

                        // Skip pure hubs and pure HID input devices.
                        // They are not communication ports (serial / ethernet).
                        if (deviceClass == "hub" || deviceClass == "input")
                            continue;

                        if (!connectors.TryGetValue(key, out var existing))
                        {
                            connectors[key] = new IoPort
                            {
                                StableId = stableId,
                                Type = "usb-port",
                                Bus = "usb",
                                IsEmpty = false,
                                DevName = instanceId,
                                DisplayLabel = $"USB Hub {hubNum} Port {portNum} – {friendly}",
                                NaturalOrder = 2000 + hubNum * 100 + portNum,
                                Properties = new Dictionary<string, string>
                                {
                                    ["hub"] = hubNum.ToString(),
                                    ["port"] = portNum.ToString(),
                                    ["location"] = loc,
                                    ["device"] = friendly,
                                    ["description"] = desc,
                                    ["instanceId"] = instanceId,
                                    ["deviceClass"] = deviceClass,
                                    ["bus"] = "usb"
                                }
                            };
                        }
                        else
                        {
                            // Multiple devices on same port (composite) – append
                            existing.Properties["device"] += "; " + friendly;
                        }
                    }
                }
                finally
                {
                    SetupDiDestroyDeviceInfoList(h);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Windows USB connector enum failed: {ex.Message}");
        }

        var result = connectors.Values.ToList();

        // Pad to AssumedUsbPortCount with empty slots if requested
        if (AssumedUsbPortCount > 0 && result.Count < AssumedUsbPortCount)
        {
            var usedPorts = new HashSet<int>(
                result.Select(p => int.TryParse(p.Properties.GetValueOrDefault("port"), out var n) ? n : 0));

            for (int i = 1; result.Count < AssumedUsbPortCount; i++)
            {
                if (usedPorts.Contains(i)) continue;
                result.Add(new IoPort
                {
                    StableId = $"usb-port:hub0:port{i}",
                    Type = "usb-port",
                    Bus = "usb",
                    IsEmpty = true,
                    DevName = "",
                    DisplayLabel = $"USB Port {i} (empty)",
                    NaturalOrder = 2000 + i,
                    Properties = new Dictionary<string, string>
                    {
                        ["port"] = i.ToString(),
                        ["source"] = "padded",
                        ["bus"] = "usb"
                    }
                });
                usedPorts.Add(i);
            }
        }

        return result;
    }

    /// <summary>
    /// Classify a USB device by its description / instance ID.
    /// Returns: "hub" | "input" | "composite" | "serial" | "ethernet" | "other"
    /// </summary>
    private static string ClassifyUsbDevice(string desc, string friendly, string instanceId)
    {
        var text = (desc + " " + friendly + " " + instanceId).ToLowerInvariant();

        if (text.Contains("hub")) return "hub";
        if (text.Contains("input") || text.Contains("hid") ||
            text.Contains("keyboard") || text.Contains("mouse")) return "input";
        if (text.Contains("composite")) return "composite";
        if (text.Contains("serial") || text.Contains("com") ||
            text.Contains("ftdi") || text.Contains("ch340") ||
            text.Contains("cp210") || text.Contains("pl2303")) return "serial";
        if (text.Contains("ethernet") || text.Contains("network") ||
            text.Contains("rndis") || text.Contains("nic")) return "ethernet";

        return "other";
    }
    private const uint DIGCF_PRESENT = 0x02;
    private const uint DIGCF_ALLCLASSES = 0x04;
    private const uint SPDRP_DEVICEDESC = 0x00;
    private const uint SPDRP_FRIENDLYNAME = 0x0C;
    private const uint SPDRP_LOCATION_INFORMATION = 0x0D;

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVINFO_DATA
    {
        public int cbSize;
        public Guid ClassGuid;
        public int DevInst;
        public IntPtr Reserved;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(
        ref Guid classGuid,
        [MarshalAs(UnmanagedType.LPWStr)] string? enumerator,
        IntPtr hwndParent,
        uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInfo(
        IntPtr deviceInfoSet,
        int memberIndex,
        ref SP_DEVINFO_DATA deviceInfoData);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool SetupDiGetDeviceRegistryProperty(
        IntPtr deviceInfoSet,
        ref SP_DEVINFO_DATA deviceInfoData,
        uint property,
        out uint propertyRegDataType,
        byte[] propertyBuffer,
        uint propertyBufferSize,
        out uint requiredSize);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInstanceId(
        IntPtr deviceInfoSet,
        ref SP_DEVINFO_DATA deviceInfoData,
        StringBuilder deviceInstanceId,
        int deviceInstanceIdSize,
        out int requiredSize);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    private static string? GetDeviceProperty(IntPtr h, ref SP_DEVINFO_DATA data, uint prop)
    {
        var buf = new byte[512];
        if (SetupDiGetDeviceRegistryProperty(h, ref data, prop, out _, buf, (uint)buf.Length, out var needed) && needed > 0)
        {
            // Registry property strings are wide
            return Encoding.Unicode.GetString(buf, 0, (int)needed).TrimEnd('\0');
        }
        return null;
    }

    private static string? GetDeviceInstanceId(IntPtr h, ref SP_DEVINFO_DATA data)
    {
        var sb = new StringBuilder(256);
        if (SetupDiGetDeviceInstanceId(h, ref data, sb, sb.Capacity, out _))
            return sb.ToString();
        return null;
    }
#else
    private static List<IoPort> EnumerateUsbConnectorsWindows() => new();
#endif
}

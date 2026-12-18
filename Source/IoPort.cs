using System.Collections.Generic;

namespace ChainView;

/// <summary>
/// Identifiable, layout-sortable IO resource.
/// Covers serial ports, Ethernet NICs, and USB connectors (attached or empty).
/// </summary>
public sealed class IoPort
{
    /// <summary>
    /// Stable identity across reboots and re-enumeration.
    /// Serial USB: serial:usb:VID:PID:SN
    /// Serial onboard: serial:onboard:...
    /// NIC: nic:machex
    /// Empty USB connector: usb-port:<topology-path>
    /// </summary>
    public string StableId { get; init; } = "";

    /// <summary>"serial" | "ethernet" | "usb-port"</summary>
    public string Type { get; init; } = "";

    /// <summary>
    /// Bus category: "usb" | "onboard" | "pci" | "unknown"
    /// </summary>
    public string Bus { get; init; } = "unknown";

    /// <summary>true when the interface or connector is on the USB bus.</summary>
    public bool IsUsb => Bus == "usb";

    /// <summary>
    /// true when this entry represents an empty USB connector
    /// (no device currently attached).
    /// </summary>
    public bool IsEmpty { get; init; }

    /// <summary>
    /// Platform device name.
    /// Serial: COM3, /dev/ttyUSB0 — this is the handle you open.
    /// Ethernet: eth0, Ethernet — the interface name; the programming endpoint
    ///           (IP address) is in Properties["endpoint"] / Properties["ipv4"].
    /// USB connector: empty when nothing is attached.
    /// </summary>
    public string DevName { get; init; } = "";

    /// <summary>Human-readable label for UI.</summary>
    public string DisplayLabel { get; init; } = "";

    /// <summary>
    /// Physical / visual order after layout mapping is applied.
    /// int.MaxValue means unmapped.
    /// </summary>
    public int LayoutIndex { get; set; } = int.MaxValue;

    /// <summary>
    /// Natural ordering hint derived from device topology
    /// (USB port path, onboard index, PCI slot, etc.).
    /// Lower values appear first when LayoutIndex is equal.
    /// </summary>
    public int NaturalOrder { get; set; } = int.MaxValue;

    public Dictionary<string, string> Properties { get; init; } = new();


    /// <summary>
    /// Gets the name of the associated branch definition in schema.
    /// </summary>
    public string DefName { get; }

    /// <summary>
    /// Gets the X,Y,Z coordinates of the unit within the deployment coordinate system.
    /// </summary>
    public double[] Pos { get; }

    /// <summary>
    /// Gets the horizontal orientation of the unit. It is the rotation of the segment around the common upright axis.
    /// </summary>
    /// <remarks>
    /// All sesgment / units are assumed to share the same upright direction; therefore
    /// only a single heading angle is required and full 3-dimensional orientation (roll, pitch, yaw) is not modeled.
    /// </remarks>
    public double Heading { get; }

    /// <summary>
    /// A descriptive text for this unit of deployment.
    /// </summary>
    public string Tip { get; }

    public bool Enabled { get; }

    public override string ToString() =>
        $"[{LayoutIndex:D2}] {(IsEmpty ? "empty" : Type),-8} {Bus,-7} {StableId,-48} {DevName,-18} {DisplayLabel}";
}
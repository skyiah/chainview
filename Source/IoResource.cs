using System.Collections.Generic;

namespace ChainView;

/// <summary>
/// Identifiable, layout-sortable IO resource (serial port or Ethernet NIC).
/// </summary>
public sealed class IoResource
{
    public string StableId { get; init; } = "";

    public string Type { get; init; } = ""; // "serial" | "ethernet"

    public string DevName { get; init; } = ""; // COM3, /dev/ttyUSB0, eth0, ...

    public string DisplayLabel { get; init; } = "";

    public int LayoutIndex { get; set; } = int.MaxValue; // physical order; MaxValue = unmapped

    public Dictionary<string, string> Properties { get; init; } = new();

    public override string ToString() =>
        $"[{LayoutIndex:D2}] {Type,-8} {StableId,-40} {DevName,-15} {DisplayLabel}";
}
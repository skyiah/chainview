using System;
using System.Threading;
using System.Threading.Tasks;
using ChainView.Aom;

namespace ChainView;

public interface IDriver : IAsyncDisposable
{
    /// <summary>Stable physical endpoint id (serial:usb:VID:PID:SN, nic:MAC, mqtt:broker, …).</summary>
    string StableId { get; }

    /// <summary>Communication type taken from the AmBus schema ("modbus-rtu", "mqtt", "slcan", …).</summary>
    string CommunicationKind { get; }

    /// <summary>Nodes currently bound to this driver (filled by the startup matcher).</summary>
    // IReadOnlyList<NodeBinding> Bindings { get; }

    /// <summary>True after a successful Start and at least one binding.</summary>
    bool IsActive { get; }

    // ----- lifecycle -----
    Task StartAsync(CancellationToken ct = default);

    Task StopAsync(CancellationToken ct = default);

    // ----- startup matching -----
    /// <summary>
    /// Non-destructive probe. Called by the matcher after the communication
    /// type has been taken from the AmBus schema.
    /// Returns true if this driver can serve the node.
    /// </summary>
    Task<bool> TryBindAsync(AmNode node, CancellationToken ct = default);

    /// <summary>Called by the matcher when a probe succeeds.</summary>
    // void AddBinding(NodeBinding binding);

    // ----- three-phase scan (always invoked on the scan thread) -----
    /// <summary>Read phase – sample inputs and fill the bound nodes’ fields.</summary>
    void ReadInto(StateMachineModel model);

    /// <summary>Write phase – push the bound nodes’ staged outputs to the wire.</summary>
    void WriteFrom(StateMachineModel model);
}
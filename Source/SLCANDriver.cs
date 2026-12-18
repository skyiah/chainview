using System;
using System.Threading;
using System.Threading.Tasks;
using Task = System.Threading.Tasks.Task;

namespace ChainView;

public sealed class SLCANDriver : AmDriver
{
    private readonly ISerialPort _port; // your abstraction over SerialPort

    // private readonly Channel<CanFrame> _rxQueue; // or a lock-free ring buffer
    private readonly object _txLock = new();

    public string CommunicationKind => "slcan";

    // background reader (port’s DataReceived or a dedicated read loop)
    private void OnBytesReceived(byte[] chunk)
    {
        // // parse SLCAN frames and post them
        // foreach (var frame in SlcanParser.Parse(chunk))
        //     _rxQueue.Writer.TryWrite(frame);
    }

    // ----- called on the scan thread -----
    public void ReadInto(AmStateMachine model)
    {
        // // drain everything that arrived since the last scan
        // while (_rxQueue.Reader.TryRead(out var frame))
        //     model.ApplyInput(Bindings, frame);   // fill node fields
    }

    public void WriteFrom(AmStateMachine model)
    {
        // var frames = model.CollectOutputs(Bindings);
        // lock (_txLock)
        // {
        //     foreach (var f in frames)
        //         _port.Write(SlcanEncoder.Encode(f));
        // }
    }

    public override bool Match(AmNode node)
    {
        throw new NotImplementedException();
    }

    public override Task ReadAsync(AmPort port, AmNode node)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> TryBindAsync(AmNode node, CancellationToken ct)
    {
        // open port if needed, send version/identify command, 
        // wait for expected reply or a heartbeat frame
        return true;
    }

    public ValueTask DisposeAsync()
    {
        throw new NotImplementedException();
    }

    public string StableId { get; }
    public bool IsActive { get; }

    public Task StartAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task StopAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
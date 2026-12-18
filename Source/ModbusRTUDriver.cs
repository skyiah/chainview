using System.Threading;
using System.Threading.Tasks;
using ChainView;
using FluentModbus;
using Task = System.Threading.Tasks.Task;

namespace ChainView;

public sealed class ModbusRtuDriver : AmDriver
{
    private readonly ISerialPort _port;
    
    private readonly ModbusRtuClient _client; // FluentModbus

    public string CommunicationKind => "modbus-rtu";

    public ModbusRtuDriver(ISerialPort port, ModbusRtuClient client)
    {
        _port = port;
        _client = client;
        // wire the client’s stream to the serial port
    }

    public void ReadInto(AmStateMachine model)
    {
        // foreach (var binding in Bindings)
        // {
        //     // FluentModbus read (holding/input/coils/discrete)
        //     var data = _client.ReadHoldingRegisters(binding.UnitId, binding.Address, binding.Count);
        //     model.ApplyInput(binding, data);
        // }
    }

    public void WriteFrom(AmStateMachine model)
    {
        // foreach (var binding in Bindings)
        // {
        //     var data = model.CollectOutput(binding);
        //     if (data is not null)
        //         _client.WriteMultipleRegisters(binding.UnitId, binding.Address, data);
        // }
    }

    public async Task<bool> TryBindAsync(AmNode node, CancellationToken ct)
    {
        // try
        // {
        //     // safe probe: read a single well-known register or device ID
        //     await _client.ReadHoldingRegistersAsync(node.UnitId, node.ProbeAddress, 1, ct);
        //     return true;
        // }
        // catch
        // {
        //     return false;
        // }
        return true;
    }

    public override bool Match(AmNode node)
    {
        throw new System.NotImplementedException();
    }

    public override Task ReadAsync(AmPort port, AmNode node)
    {
        throw new System.NotImplementedException();
    }

    public ValueTask DisposeAsync()
    {
        throw new System.NotImplementedException();
    }

    public string StableId { get; }
    public bool IsActive { get; }
    public Task StartAsync(CancellationToken ct = default)
    {
        throw new System.NotImplementedException();
    }

    public Task StopAsync(CancellationToken ct = default)
    {
        throw new System.NotImplementedException();
    }
}
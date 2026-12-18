using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using ChainView;
using Task = System.Threading.Tasks.Task;

namespace ChainView;

public sealed class MqttDriver : AmDriver
{
    private readonly Channel<(string Topic, byte[] Payload)> _inbox = Channel.CreateUnbounded<(string, byte[])>();

    public string CommunicationKind => "mqtt";

    public bool Matches(string topic) => /* topic filter from NodeBinding */ true;

    public void EnqueueIncoming(string topic, ReadOnlyMemory<byte> payload)
        => _inbox.Writer.TryWrite((topic, payload.ToArray()));


    public override bool Match(AmNode node)
    {
        throw new NotImplementedException();
    }

    public override Task ReadAsync(AmPort port, AmNode node)
    {
        throw new NotImplementedException();
    }

    public Task<bool> TryBindAsync(AmNode node, CancellationToken ct)
    {
        // for MQTT a “probe” can be: topic pattern is valid
        // and/or a retained message already exists
        return Task.FromResult(true);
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
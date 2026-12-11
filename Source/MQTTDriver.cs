using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using ChainView.Aom;

namespace ChainView;

public sealed class MqttDriver : IDriver
{
    private readonly Channel<(string Topic, byte[] Payload)> _inbox = Channel.CreateUnbounded<(string, byte[])>();

    public string CommunicationKind => "mqtt";

    public bool Matches(string topic) => /* topic filter from NodeBinding */ true;

    public void EnqueueIncoming(string topic, ReadOnlyMemory<byte> payload)
        => _inbox.Writer.TryWrite((topic, payload.ToArray()));

    // ----- scan thread -----
    public void ReadInto(StateMachineModel model)
    {
        // while (_inbox.Reader.TryRead(out var msg))
        //     model.ApplyInput(Bindings, msg.Topic, msg.Payload);
    }

    public void WriteFrom(StateMachineModel model)
    {
        // foreach (var (topic, payload) in model.CollectMqttOutputs(Bindings))
        //     _server.InjectApplicationMessage(/* publish back out */);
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
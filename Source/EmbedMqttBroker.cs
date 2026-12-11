using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using MQTTnet.Server;

namespace ChainView;

public sealed class EmbeddedMqttBroker : IHostedService
{
    private readonly MqttServer _server;
    private readonly IDriverRegistry _registry; // or a dedicated router

    public async Task StartAsync(CancellationToken ct)
    {
        _server.InterceptingPublishAsync += OnInterceptingPublish;
        await _server.StartAsync();
    }

    private Task OnInterceptingPublish(InterceptingPublishEventArgs e)
    {
        // do not filter – accept every topic
        var topic = e.ApplicationMessage.Topic;
        var payload = e.ApplicationMessage.Payload;

        // hand to every MQTT driver that claims this topic/node
        foreach (var driver in _registry.DriversOfKind("mqtt"))
        {
            // if (driver is MqttDriver mqtt && mqtt.Matches(topic))
            //     mqtt.EnqueueIncoming(topic, payload);
        }

        // optionally still deliver to other subscribers if you want
        // e.ProcessPublish = true;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
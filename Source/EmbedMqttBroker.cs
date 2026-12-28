using System;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet.Server;

namespace ChainView;

public sealed class MqttTransport : AmTransport
{
    private readonly MqttServer _server;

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


        // optionally still deliver to other subscribers if you want
        // e.ProcessPublish = true;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
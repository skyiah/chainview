using System.Collections.Generic;
using Opc.Ua;
using Opc.Ua.Server;

namespace ChainView;

public class MyEdgeServer : StandardServer
{
    protected override MasterNodeManager CreateMasterNodeManager(
        IServerInternal server,
        ApplicationConfiguration configuration)
    {
        // Register your node manager(s) here
        var nodeManagers = new List<IAsyncNodeManager>
        {
            new EdgeNodeManager(server, configuration)
        };

        return new MasterNodeManager(server, configuration, null, nodeManagers.ToArray());
    }

    public MyEdgeServer(ITelemetryContext telemetry) : base(telemetry)
    {
    }


    protected override void OnServerStarting(ApplicationConfiguration configuration)
    {
        base.OnServerStarting(configuration);
        // Additional startup logic if needed
    }
}
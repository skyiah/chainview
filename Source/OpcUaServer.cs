using System.Threading.Tasks;
using Opc.Ua;
using Opc.Ua.Configuration;

namespace ChainView;

public class OpcUaServer
{
    static async Task abc()
    {
        var application = new ApplicationInstance(DefaultTelemetry.Create(null))
        {
            ApplicationName = "EdgeController",
            ApplicationType = ApplicationType.Server,
            ConfigSectionName = "EdgeControllerServer" // optional XML config
        };

// Load config (XML or programmatic)
        // await application.LoadApplicationConfiguration(false);
        // await application.CheckApplicationInstanceCertificate(false, 0);

// Start with your custom server class
        var server = new MyEdgeServer(DefaultTelemetry.Create(null)); // inherits StandardServer
        await application.StartAsync(server);

// Keep the process alive; stop with application.Stop() when shutting down
    }
}
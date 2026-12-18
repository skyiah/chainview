using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace ChainView;

public class AmPort : AmNode
{
    public string Key { get; }

    public string Bus { get; }

    public bool Started { get; set; }

    // serial port fields (System.IO.Ports.SerialPort or your abstraction)
    private IoPort? ioPort;

    public AmPort(string key, object schema, object deploy) : base(null, key, schema)
    {
        Key = key;
        // bus, pos, heading, tip, enabled from deploy/schema
        // BusProfile = AmBus.Get(Bus);
    }

    public async Task InitAsync()
    {
        /* open port, set status – same as JS */
    }

    public async Task ScanAsync(bool writePhase)
    {
        await ScanNodeAsync(this, writePhase);
    }

    private async Task ScanNodeAsync(AmNode node, bool writePhase)
    {
        if (node.Adapter != null)
        {
            try
            {
                // if (!writePhase && node.CanRead) await node.Adapter.ReadAsync(this, node);
                // if (writePhase && node.CanWrite) await node.Adapter.WriteAsync(this, node);
            }
            catch
            {
                node.Status = AmStatus.Warning;
            }
        }
        foreach (var child in node._children.Values.OfType<AmNode>())
            await ScanNodeAsync(child, writePhase);
    }

    public async Task<DataView> ExchangeAsync(byte[] req)
    {
        /* retry + sendAndReceive */
        return null;
    }
}
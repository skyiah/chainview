using System.Collections.Concurrent;
using ChainFX.Web;

namespace ChainView;

/// <summary>
/// A local web proxy of Modbus TCP.
/// </summary>
public class MainService : WebService
{
    private readonly ConcurrentDictionary<byte, string> sdf;

    public void @default(WebContext wc, int slaveId)
    {
        wc.GivePage(200, h =>
        {
            h.ALERT("asdsadf");
        });
    }



    public void coil(WebContext wc, int slaveId)
    {
    }

    public void discrete(WebContext wc, int slaveId)
    {
    }

    public void holding(WebContext wc, int slaveId)
    {
    }

    public void input(WebContext wc, int slaveId)
    {
    }
}
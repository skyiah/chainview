using Task = System.Threading.Tasks.Task;

namespace ChainView;

public class EtherNetIpDriver : AmDriver
{
    public override bool Match(AmNode node)
    {
        throw new System.NotImplementedException();
    }

    public override Task ReadAsync(AmPort port, AmNode node)
    {
        throw new System.NotImplementedException();
    }
}
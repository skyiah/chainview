using Task = System.Threading.Tasks.Task;

namespace ChainView;

public class BACnetDriver : AmDriver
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
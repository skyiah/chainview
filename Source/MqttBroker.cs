using System.Threading.Tasks;
using ChainFX;
using ChainFX.Web;

namespace ChainView;

public class MqttBroker : MsgBroker
{
    public override Task<bool> OnSubscribe(MsgContext mc, INub accessor)
    {
        throw new System.NotImplementedException();
    }

    public override Task<bool> OnPublish(MsgContext mc, INub accessor, JObj data)
    {
        throw new System.NotImplementedException();
    }

    protected override Task<IPrincipal> GetPrincipalAsync(string user, string password)
    {
        throw new System.NotImplementedException();
    }
}
using System.Threading.Tasks;
using ChainView.Aom;

namespace ChainView;

public abstract class AmDriver
{
    public AmBus Buses => 0;

    public virtual bool CanRead => false;

    public virtual bool CanWrite => false;

    public abstract bool Match(AmNode node);

    public abstract Task ReadAsync(AmBranch branch, AmNode node);

    public virtual Task WriteAsync(AmBranch branch, AmNode node) => Task.CompletedTask;
}
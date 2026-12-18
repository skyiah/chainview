using System.Threading.Tasks;
using ChainView;
using Task = System.Threading.Tasks.Task;

namespace ChainView;

public abstract class AmDriver
{
    
    // filtering attributes
    
    // bus type: serial , ethernet
    
    // direction: poll, event
    
    // serial
    //      poll ->
    //          modbus rtu / lora transparent
    //          custom rtu / lora transparent
    //      event ->
    //          slcan
    // ethernet
    //      poll ->
    //          modbus tcp
    //          custom tcp socket
    //          bacnet/ip
    //      event ->
    //          mqtt

    public ITransport Context { get; }

    public AmBus Buses => 0;

    public virtual bool CanRead => false;

    public virtual bool CanWrite => false;

    public abstract bool Match(AmNode node);

    public abstract Task ReadAsync(AmPort port, AmNode node);

    public virtual Task WriteAsync(AmPort port, AmNode node) => Task.CompletedTask;
}
using System;

namespace ChainView;

public class AmTrigger
{
    public string Tip { get; }
    
    public object? Arg { get; }
    
    public Func<AmPort, bool> When { get; } // compiled the same way
}
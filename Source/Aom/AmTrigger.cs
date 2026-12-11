using System;

namespace ChainView.Aom;

public class AmTrigger
{
    public string Tip { get; }
    public object? Arg { get; }
    public Func<AmBranch, bool> When { get; } // compiled the same way
}
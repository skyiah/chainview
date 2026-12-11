using System.Collections.Generic;

namespace ChainView.Aom;

public class AmNode : AmState
{
    public int[]? Size { get; }
    public double[]? Pos { get; set; }
    public string? Addr { get; }
    public AmDriver? Adapter { get; set; }

    public Dictionary<string, AmState> Members { get; } = new();

    public AmNode(AmNode? parent, string name, object schemaNode) : base(parent, name)
    {
        // pull size/pos/addr/dimen from schemaNode …
        // recursively create child State / Node objects and add to Members
    }

    public bool CanRead => Adapter?.CanRead ?? false;
    public bool CanWrite => Adapter?.CanWrite ?? false;
}
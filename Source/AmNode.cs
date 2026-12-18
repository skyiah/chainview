using System.Collections;
using System.Collections.Generic;

namespace ChainView;

public class AmNode : AmState, IEnumerable<AmState>
{
    public int[] Size { get; }

    public double[] Pos { get; set; }

    public string Addr { get; }

    public AmDriver Adapter { get; set; }

    public Dictionary<string, AmState> _children { get; } = new();

    public AmNode(AmNode parent, string name, object schemaNode) : base(parent, name)
    {
        // pull size/pos/addr/dimen from schemaNode …
        // recursively create child State / Node objects and add to Members
    }

    public bool CanRead => Adapter?.CanRead ?? false;

    public bool CanWrite => Adapter?.CanWrite ?? false;

    public AmState this[string name] => _children[name];

    public bool TryGetChild(string name, out AmState child) => _children.TryGetValue(name, out child);

    public IEnumerator<AmState> GetEnumerator() => _children.Values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
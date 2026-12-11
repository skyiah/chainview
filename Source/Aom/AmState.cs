using System;
using System.Collections.Generic;

namespace ChainView.Aom;

public abstract class AmState
{
    public string Name { get; }
    
    public AmNode? Parent { get; }
    
    public object? Value { get; set; }
    
    public AmStatus Status { get; set; } = AmStatus.Off;

    protected readonly double[]? Range;
    
    protected readonly object? EnumSpec; // or a proper enum type later

    private readonly Func<object>? _exprFn;
    
    private readonly Queue<double> _history = new();

    protected AmState(AmNode? parent, string name, object? spec = null, string? expr = null)
    {
        Parent = parent;
        Name = name;
        // range / enum parsing omitted for brevity – same logic as JS
        if (!string.IsNullOrEmpty(expr))
            _exprFn = TaskCompiler.CompileExpression(expr); // see below
    }

    public object? EvalExpr() => _exprFn?.Invoke();

    public IEnumerable<double> History => _history; // newest first, matching JS iterator
}
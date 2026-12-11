using System;
using System.Collections;
using System.Collections.Generic;

namespace ChainView.Aom;

public class AmTask
{
    public string Name { get; }
    
    public Func<ScriptGlobals, IEnumerator> Compiled { get; }
    
    public List<AmTrigger> Triggers { get; } = new();

    public AmTask(string name, string routineSource, IEnumerable<AmTrigger>? triggers = null)
    {
        Name = name;
        Compiled = TaskCompiler.CompileRoutine(routineSource);
        if (triggers != null) Triggers.AddRange(triggers);
    }

    public TaskAct Start(AmBranch branch, object? arg = null, TaskAct? caller = null)
    {
        var enumerator = Compiled(new ScriptGlobals(branch, arg));
        return new TaskAct(this, enumerator, caller);
    }
}
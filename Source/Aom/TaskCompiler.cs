using System;
using System.Collections;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;

namespace ChainView.Aom;

public static class TaskCompiler
{
    private static readonly ScriptOptions Options = ScriptOptions.Default
        .WithReferences(typeof(object).Assembly, typeof(AmBranch).Assembly)
        .WithImports("System", "System.Collections", "ChainAm");

    public static Func<ScriptGlobals, IEnumerator> CompileRoutine(string userCode)
    {
        var wrapped = $$"""
                        IEnumerator Run()
                        {
                            {{userCode}}
                            yield break;
                        }
                        return Run();
                        """;

        var script = CSharpScript.Create<IEnumerator>(wrapped, Options, typeof(ScriptGlobals));
        var diags = script.Compile();
        if (diags.Any(d => d.Severity == DiagnosticSeverity.Error))
            throw new Exception(string.Join("\n", diags));

        var runner = script.CreateDelegate();
        return g => runner(g).GetAwaiter().GetResult();
    }

    public static Func<object?> CompileExpression(string expr)
    {
        var script = CSharpScript.Create<object?>(expr, Options);
        script.Compile();
        var runner = script.CreateDelegate();
        return () => runner(null).GetAwaiter().GetResult();
    }
}
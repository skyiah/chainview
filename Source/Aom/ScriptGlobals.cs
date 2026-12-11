using System.Collections.Generic;

namespace ChainView.Aom;

public class ScriptGlobals
{
    public AmBranch Branch { get; }
    public object? Arg { get; }

    public ScriptGlobals(AmBranch branch, object? arg = null)
    {
        Branch = branch;
        Arg = arg;
    }

    // optional convenience properties so scripts can write Level, Pump, …


    public static double AVG(IEnumerable<double> values, int windowSecs)
    {
        /* … */
        return 0;
    }

    public static double MIN(IEnumerable<double> values, int windowSecs)
    {
        /* … */
        return 0;
    }

    public static double MAX(IEnumerable<double> values, int windowSecs)
    {
        /* … */
        return 0;
    }

    public static double STD(IEnumerable<double> values, int windowSecs)
    {
        /* … */
        return 0;
    }

    public static AmTrend TREND(IEnumerable<double> values, int windowSecs)
    {
        /* … */
        return 0;
    }
}
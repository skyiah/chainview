using System.Collections.Generic;

namespace ChainView;

public class ScriptGlobals
{
    public AmPort Port { get; }

    public object? Arg { get; }

    public ScriptGlobals(AmPort port, object? arg = null)
    {
        Port = port;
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
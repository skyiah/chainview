using System;
using System.Collections.Generic;

namespace ChainView;

public interface IDriverRegistry
{
    /// <summary>
    /// All drivers that were successfully started and have at least one binding.
    /// Ordered for human/layout consistency (onboard first, then USB by stable ID).
    /// </summary>
    IReadOnlyList<AmDriver> ActiveDrivers { get; }

    /// <summary>Every discovered driver, bound or not.</summary>
    IReadOnlyList<AmDriver> AllDrivers { get; }

    /// <summary>Lookup by the stable ID generated at discovery.</summary>
    AmDriver Find(string stableId);

    /// <summary>Drivers of a given communication kind (used by the matcher).</summary>
    IEnumerable<AmDriver> DriversOfKind(string communicationKind);

    /// <summary>
    /// Raised when the set of drivers or their bindings changes
    /// (startup completion, hot-plug, manual re-bind).
    /// </summary>
    event EventHandler Changed;

    // ----- optional but useful -----
    /// <summary>Immutable snapshot of the current binding table (node address → stable ID).</summary>
    IReadOnlyDictionary<string, string> BindingTable { get; }
}
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ChainView;

public interface IAmBridge
{
    Task<JsonElement> InvokeAsync(string cmd, JsonElement payload, CancellationToken ct = default);

    Task<StateTree> GetStateTreeAsync(CancellationToken ct = default);
    
    event EventHandler<StateTree>? StateTreePushed; // optional
}
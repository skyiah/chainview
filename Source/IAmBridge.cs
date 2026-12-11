using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ChainFX;

namespace ChainView;

public interface IAmBridge
{
    Task<JsonElement> InvokeAsync(string cmd, JObj payload, CancellationToken ct = default);
    Task<StateTree> GetStateTreeAsync(CancellationToken ct = default);
    event EventHandler<StateTree>? StateTreePushed; // optional
}
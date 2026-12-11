using System;
using System.Threading;
using System.Threading.Tasks;
using ChainFX;

namespace ChainView;

using System.Collections.Concurrent;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Platform;

public sealed class LocalWebViewBridge : IAmBridge, IDisposable
{
    private readonly NativeWebView _webView;
    
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> _pending = new();
    
    private readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // Windows fast-path cache
    private object? _coreWebView2; // ICoreWebView2 when available
    
    private bool _useWebView2FastPath;

    public LocalWebViewBridge(NativeWebView webView)
    {
        _webView = webView ?? throw new ArgumentNullException(nameof(webView));
        _webView.WebMessageReceived += OnWebMessageReceived;
        _webView.NavigationCompleted += OnNavigationCompleted;
    }

    public event EventHandler<StateTree>? StateTreePushed;

    // ---------- IAmBridge ----------

    public Task<JsonElement> InvokeAsync(string cmd, JsonElement payload, CancellationToken ct = default)
    {
        var id = Guid.NewGuid().ToString("N");
        var tcs = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = tcs;

        var envelope = new { id, cmd, payload };
        var json = JsonSerializer.Serialize(envelope, _json);

        PostToJs(json);

        if (ct.CanBeCanceled)
            ct.Register(() =>
            {
                if (_pending.TryRemove(id, out var src)) src.TrySetCanceled();
            });

        return tcs.Task;
    }

    public async Task<StateTree> GetStateTreeAsync(CancellationToken ct = default)
    {
        // var result = await InvokeAsync("getStateTree", default, ct).ConfigureAwait(false);
        // return result.Deserialize<StateTree>(_json)!;
        return null;
    }

    // ---------- messaging ----------

    private void PostToJs(string json)
    {
        if (_useWebView2FastPath && _coreWebView2 is not null)
        {
            // Windows fast path – direct CoreWebView2
            // (actual call depends on the COM/WinRT projection you use)
            // coreWebView2.PostWebMessageAsJson(json);
            PostWebMessageAsJsonFast(json);
            return;
        }

        // Portable Avalonia path
        Avalonia.Threading.Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                // JS side listens via the client-lib shim
                await _webView.InvokeScript(
                    $"window.amNative && window.amNative._onHostMessage({json})");
            }
            catch
            {
                // log / ignore – page may still be loading
            }
        });
    }

    private void OnWebMessageReceived(object? sender, WebMessageReceivedEventArgs e)
    {
        // Portable path (and also used if WebView2 messages are routed here)
        HandleIncoming(e.Body);
    }

    private void HandleIncoming(string? body)
    {
        if (string.IsNullOrEmpty(body)) return;

        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            // push event?
            if (root.TryGetProperty("event", out var ev) &&
                ev.GetString() == "stateTree" &&
                root.TryGetProperty("result", out var treeEl))
            {
                var tree = treeEl.Deserialize<StateTree>(_json);
                if (tree is not null)
                    StateTreePushed?.Invoke(this, tree);
                return;
            }

            // request/response
            if (!root.TryGetProperty("id", out var idEl)) return;
            var id = idEl.GetString();
            if (id is null || !_pending.TryRemove(id, out var tcs)) return;

            if (root.TryGetProperty("ok", out var ok) && ok.GetBoolean())
                tcs.TrySetResult(root.GetProperty("result"));
            else
                tcs.TrySetException(new InvalidOperationException(
                    root.TryGetProperty("error", out var err) ? err.GetString() : "unknown"));
        }
        catch (Exception ex)
        {
            // log malformed message
        }
    }

    // ---------- Windows fast-path switch ----------

    private void OnNavigationCompleted(object? sender, WebViewNavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess) return;

        TryEnableWebView2FastPath();
    }

    private void TryEnableWebView2FastPath()
    {
        if (_webView.TryGetPlatformHandle() is IWindowsWebView2PlatformHandle handle)
        {
            // Obtain the real CoreWebView2.
            // Exact cast / GetCoreWebView2Controller depends on Avalonia version
            // and whether you use the COM or WinRT projection.
            _coreWebView2 = handle; // placeholder – replace with real CoreWebView2
            _useWebView2FastPath = _coreWebView2 is not null;

            if (_useWebView2FastPath)
            {
                // Optionally subscribe to CoreWebView2.WebMessageReceived
                // directly for the absolute lowest latency path and
                // route those events into HandleIncoming.
            }
        }
    }

    // Placeholder for the actual WebView2 call
    private void PostWebMessageAsJsonFast(string json)
    {
        // coreWebView2.PostWebMessageAsJson(json);
        // or the WinRT equivalent
    }

    public Task<JsonElement> InvokeAsync(string cmd, JObj payload, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public void Dispose()
    {
        _webView.WebMessageReceived -= OnWebMessageReceived;
        _webView.NavigationCompleted -= OnNavigationCompleted;
        foreach (var tcs in _pending.Values)
            tcs.TrySetCanceled();
        _pending.Clear();
    }
}
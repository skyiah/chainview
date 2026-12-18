using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;

namespace ChainView;

public class MainWindow : Window
{
    private readonly NativeWebView _webView;

    private readonly TextBlock _statusText;

    public MainWindow()
    {
        Icon = new WindowIcon("logo.ico");
        Title = "ChainView Browser";
        Width = 1200;
        Height = 800;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        // Grid: WebView takes remaining space, status bar fixed at bottom
        var grid = new Grid
        {
            RowDefinitions = new RowDefinitions("*,Auto")
        };

        // WebView – majority of the window
        _webView = new NativeWebView
        {
            Source = new Uri("http://localhost/am/2/base")
        };
        _webView.NavigationCompleted += async (_, e) =>
        {
            if (!e.IsSuccess) return;

            var serials = IoExplorer.GetSerialPorts();
            var nics = IoExplorer.GetEthernetNics();

            // single line – creates window.edgeHost that JS can use forever after
            await _webView.InvokeScript($"window.edgeHost = 2;");
        };

        _webView.WebMessageReceived += OnWebMessageReceived;
        _webView.NavigationCompleted += OnNavigationCompleted;

        Grid.SetRow(_webView, 0);
        grid.Children.Add(_webView);

        // Status bar at the bottom
        var statusBar = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#F0F0F0")),
            BorderBrush = new SolidColorBrush(Color.Parse("#CCC")),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(8, 4)
        };

        _statusText = new TextBlock
        {
            Text = "Ready",
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.Parse("#333")),
            VerticalAlignment = VerticalAlignment.Center
        };
        statusBar.Child = _statusText;

        Grid.SetRow(statusBar, 1);
        grid.Children.Add(statusBar);

        Content = grid;

        // Optional: update status on navigation
        _webView.NavigationStarted += (_, e) =>
            _statusText.Text = $"Navigating to {e.Request?.PathAndQuery}…";

        _webView.NavigationCompleted += (_, e) => _statusText.Text = e.IsSuccess
            ? $"Loaded {_webView.Source}"
            : $"Failed: {e}";
    }


    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> _pending = new();

    private readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // Windows fast-path cache
    private object? _coreWebView2; // ICoreWebView2 when available

    private bool _useWebView2FastPath;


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

    public async Task<AmStateMachine> GetStateTreeAsync(CancellationToken ct = default)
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
        Dispatcher.Post(async () =>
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
                var tree = treeEl.Deserialize<AmStateMachine>(_json);
                // if (tree is not null)
                //     StateTreePushed?.Invoke(this, tree);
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


    public void Dispose()
    {
        _webView.WebMessageReceived -= OnWebMessageReceived;
        _webView.NavigationCompleted -= OnNavigationCompleted;
        foreach (var tcs in _pending.Values)
            tcs.TrySetCanceled();
        _pending.Clear();
    }
}
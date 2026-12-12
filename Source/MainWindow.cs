using System;
using Avalonia.Media;

namespace ChainView;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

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
            Source = new Uri("https://www.skyiah.com/am/2/base")
        };
        _webView.NavigationCompleted += async (_, e) =>
        {
            if (!e.IsSuccess) return;

            var serials = IoExplorer.GetSerialPorts();
            var nics = IoExplorer.GetEthernetNics();

            // single line – creates window.edgeHost that JS can use forever after
            await _webView.InvokeScript($"window.edgeHost = 2;");
        };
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

        _webView.NavigationCompleted += (_, e) =>
            _statusText.Text = e.IsSuccess
                ? $"Loaded {_webView.Source}"
                : $"Failed: {e}";
    }
}
using System;
using Avalonia;

namespace ChainView;

public class MainApp
{
    [STAThread]
    static void Main(string[] args)
    {
        var builder = AppBuilder.Configure<ViewApp>().UsePlatformDetect();
        builder.StartWithClassicDesktopLifetime(args);
    }
}
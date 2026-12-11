using System;
using Avalonia;
using ChainFX;

namespace ChainView;

public class MainApp : FrameworkApp
{
    [STAThread]
    static void Main(string[] args)
    {
        CreateBroker<MqttBroker>();

        CreateService<MainService>(string.Empty);

        StartAsync(waitOn: false);

        var builder = AppBuilder.Configure<ViewApp>().UsePlatformDetect();
        builder.StartWithClassicDesktopLifetime(args);
    }
}
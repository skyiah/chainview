using System;
using Avalonia;

namespace ChainView;

public class MainApp
{
    [STAThread]
    static void Main(string[] args)
    {
        var layout = IoExplorer.LoadLayoutMapping("layout.json");

        // Or individually
        var serials = IoExplorer.GetSerialPorts(layout);
        var nics = IoExplorer.GetEthernetNics(layout);
        var usbSlots = IoExplorer.GetUsbConnectors(layout); // includes empty ones

        IoExplorer.SaveLayoutMapping("layuout.json", layout);
        
        var builder = AppBuilder.Configure<ViewApp>().UsePlatformDetect();
        builder.StartWithClassicDesktopLifetime(args);
    }
}
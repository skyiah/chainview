using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace ChainView;

public class ViewApp : Application
{
    public override void Initialize()
    {
        // No XAML
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
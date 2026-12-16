using Microsoft.Extensions.DependencyInjection;

namespace Oblivionis.App;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell())
        {
            Width = 900,
            Height = 760,
            MinimumWidth = 420,
            MinimumHeight = 500
        };

        var display = DeviceDisplay.Current.MainDisplayInfo;
        window.X = (display.Width / display.Density - window.Width) / 2;
        window.Y = (display.Height / display.Density - window.Height) / 2;

        return window;
    }
}
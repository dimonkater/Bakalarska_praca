using Avalonia;

namespace ProgramovaciTrener.Avalonia;

internal class Program
{
    // Bod vstupu do aplikácie. Avalonia potrebuje vlastný bootstrap
    // namiesto WPF-ovského "StartupUri" mechanizmu.
    [STAThread]
    public static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()   // sám rozpozná Windows/Linux/macOS a zvolí vhodný backend
            .WithInterFont()
            .LogToTrace();
}

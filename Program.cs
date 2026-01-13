using Avalonia;
using System;

namespace capture_img;

class Program
{
    public static string GateEntry { get; private set; } = "DefaultGate";
    public static string RtspUrl { get; private set; } = "rtsp://admin:Master@2025@114.143.137.246:554/Streaming/Channels/101";

    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length > 0) GateEntry = args[0];
        if (args.Length > 1) RtspUrl = args[1];

        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}

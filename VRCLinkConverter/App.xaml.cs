using System.Windows;
using System.Windows.Interop;
using VRCLinkConverter.Services;
using VRCLinkConverter.ViewModels;
using VRCLinkConverter.Views;

namespace VRCLinkConverter;

public partial class App : Application
{
    private readonly EventWaitHandle show = new(false, EventResetMode.AutoReset, @"Local\VRCLinkConverter.Show");
    private readonly ClipboardService clipboard = new();
    private Mutex? instance;
    private RegisteredWaitHandle? wait;
    private TrayService? tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        instance = new(false, @"Local\VRCLinkConverter.Instance", out var first);
        if (!first)
        {
            show.Set();
            Shutdown();
            return;
        }

        var model = new MainViewModel(clipboard);
        var window = new MainWindow(model);
        MainWindow = window;
        clipboard.Attach(new WindowInteropHelper(window).EnsureHandle());
        model.Start();
        tray = new TrayService(model, window.Restore, () =>
        {
            window.Exiting = true;
            Shutdown();
        });
        window.Closed += (_, _) => Shutdown();
        wait = ThreadPool.RegisterWaitForSingleObject(show, (_, _) =>
            Dispatcher.BeginInvoke(window.Restore), null, Timeout.Infinite, false);
        if (!e.Args.Contains("--tray")) window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        wait?.Unregister(null);
        clipboard.Dispose();
        tray?.Dispose();
        show.Dispose();
        instance?.Dispose();
        base.OnExit(e);
    }
}

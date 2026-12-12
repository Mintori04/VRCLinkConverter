using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using VRCLinkConverter;
using VRCLinkConverter.Models;
using VRCLinkConverter.Services;
using VRCLinkConverter.ViewModels;
using VRCLinkConverter.Views;

internal static class Program
{
    private const string Id = "-QxO5wZJsJY";
    private const string Short = "https://youtu.be/" + Id;
    private static int count;

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine($"PASS {++count} {name}");
    }


    private static void Main(string[] args)
    {
        var settings = new AppSettings();
        foreach (var url in new[] { Short, Short + "?si=abc", "https://youtube.com/watch?v=" + Id,
            "https://www.youtube.com/watch?list=test&v=" + Id + "&t=10",
            "https://m.youtube.com/watch?v=" + Id, "https://youtube.com/shorts/" + Id,
            "https://www.youtube.com/live/" + Id, "http://YOUTU.BE/" + Id })
            Check(LinkConverterService.Convert(url, settings)?.Converted == settings.Server + url, url);

        foreach (var bad in new[] { "", "normal", "not " + Short, Short + "\ntext", Short + "x",
            "https://youtube.com/watch?v=", "https://youtube.com/watch?v=short",
            "https://youtube.com/watch?v=" + Id + "&v=" + Id, "https://evil.youtube.com/watch?v=" + Id,
            "https://youtube.com.example/watch?v=" + Id, "ftp://youtu.be/" + Id,
            "https://example.com@youtu.be/" + Id, "https://youtu.be:88/" + Id,
            settings.Server + Short, "https://youtube.com/playlist?list=abc" })
            Check(LinkConverterService.Convert(bad, settings) == null, "reject " + bad);

        Check(LinkConverterService.Convert(Short, new() { Rule = LinkRule.Encoded })?.Converted
            == settings.Server + Uri.EscapeDataString(Short), "encoded");
        Check(LinkConverterService.Convert(Short, new() { Rule = LinkRule.Guided })!.Converted
            .EndsWith("colon:" + Short), "guided");
        Check(!LinkConverterService.ValidServer("http://example.com/?v=")
            && !LinkConverterService.ValidServer("https://youtube.com/watch?v="), "invalid servers");

        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var store = new SettingsService(folder.FullName);
            settings.Notify = true;
            settings.Rule = LinkRule.Guided;
            store.Save(settings);
            Check(store.Load(out var failed) == settings && !failed, "settings round trip");
            File.WriteAllText(Path.Combine(folder.FullName, "settings.json"), "{");
            Check(!store.Load(out failed).Monitor && failed, "broken settings");
        }
        finally { folder.Delete(true); }
        if (!args.Contains("--isolated")) return;

        // Never write to an interactive clipboard. A fresh station has its own clipboard.
        var station = CreateWindowStation(null, 0, 0x000F037F, 0);
        if (station == 0 || !SetProcessWindowStation(station) || GetProcessWindowStation() != station)
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        var desktop = CreateDesktop("Default", null, 0, 0, 0x000F01FF, 0);
        if (desktop == 0 || !SetThreadDesktop(desktop))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        var worker = new Thread(args.Contains("--app") ? new ThreadStart(AppSmoke) : Integration);
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
        worker.Join();
    }

    private static void AppSmoke()
    {
        if (Mutex.TryOpenExisting(@"Local\VRCLinkConverter.Instance", out var existing))
        {
            existing.Dispose();
            throw new InvalidOperationException("Close the running converter before the app smoke test.");
        }
        var app = new App();
        app.InitializeComponent();
        app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            var main = (MainWindow)app.MainWindow;
            Check(main.IsVisible, "app startup");
            main.Exiting = true;
            main.Close();
        });
        Check(app.Run() == 0, "app shutdown");
    }

    private static void Integration()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources = new ResourceDictionary { Source = new Uri("/VRCLinkConverter;component/Themes/AppResources.xaml", UriKind.Relative) };
        using var service = new ClipboardService();
        var folder = Directory.CreateTempSubdirectory();
        var model = new MainViewModel(service, new SettingsService(folder.FullName));
        using var tray = new TrayService(model, () => { }, () => { });
        var window = new MainWindow(model);
        window.Show();
        service.Attach(new WindowInteropHelper(window).Handle);
        Check(service.Enable(true), "listener");
        var settings = new SettingsWindow(new SettingsViewModel(model));
        settings.Show();
        Render(settings, "settings");
        settings.Close();
        int events = 0;
        service.Converted += _ => events++;
        Clipboard.SetText(Short);
        Pump();
        Check(Clipboard.GetText() == AppSettings.DefaultServer + Short && events == 1, "auto and no loop");
        Render(window, "main");
        model.CopyCommand.Execute(Short);
        Pump();
        Check(Clipboard.GetText() == Short && events == 1, "copy original");
        foreach (var format in new[] { "ExcludeClipboardContentFromMonitorProcessing",
            "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard" })
        {
            var data = new DataObject();
            data.SetText(Short);
            data.SetData(format, new MemoryStream(BitConverter.GetBytes(0)));
            Clipboard.SetDataObject(data, true);
            Pump();
            Check(Clipboard.ContainsData(format) && Clipboard.GetText() == Short && events == 1,
                $"keep protected clipboard: {format}");
        }
        Clipboard.SetFileDropList(new System.Collections.Specialized.StringCollection { Environment.ProcessPath! });
        Pump();
        Check(Clipboard.ContainsFileDropList(), "file");
        Clipboard.SetText("plain");
        Pump();
        Check(Clipboard.GetText() == "plain", "plain text");
        Clipboard.SetImage(new RenderTargetBitmap(8, 8, 96, 96, System.Windows.Media.PixelFormats.Pbgra32));
        Pump();
        Check(Clipboard.ContainsImage(), "image");
        Clipboard.SetText(Short);
        Clipboard.SetText(Short + "?t=10");
        Pump();
        Check(Clipboard.GetText() == AppSettings.DefaultServer + Short + "?t=10", "rapid copies");
        Check(OpenClipboard(0), "lock");
        var copy = service.Copy("retry");
        Check(!copy.IsCompleted, "busy");
        CloseClipboard();
        Pump();
        Check(copy.Result && service.Paste().Result == "retry", "retry");
        service.Enable(false);
        Check(OpenClipboard(0), "lock before manual copy");
        var pending = service.Copy("pending");
        CloseClipboard();
        Clipboard.SetText("newer");
        Pump();
        Check(pending.IsCompletedSuccessfully && !pending.Result && Clipboard.GetText() == "newer",
            "manual retry preserves newer clipboard with monitoring off");
        Clipboard.SetText(Short);
        Pump();
        Check(Clipboard.GetText() == Short, "off");
        model.PasteCommand.Execute(null);
        model.ConvertCommand.Execute(null);
        Check(Clipboard.GetText() == AppSettings.DefaultServer + Short, "manual conversion");
        using (var draft = new SettingsViewModel(model))
        {
            draft.Draft.Notify = true;
            model.Toggle();
            Check(!model.Settings.Monitor && !draft.Monitor, "tray updates open settings");
            draft.SaveCommand.Execute(null);
            Check(!service.Enabled && !model.Settings.Monitor && model.Settings.Notify,
                "saving another setting preserves tray change");
        }
        model.Toggle();
        Check(service.Enabled && model.Settings.Monitor, "toggle on");
        window.Close();
        Check(!window.IsVisible && window.IsLoaded, "hide on close");
        window.Restore();
        Check(window.IsVisible, "restore");
        service.Dispose();
        var closed = false;
        window.Closed += (_, _) => closed = true;
        window.Exiting = true;
        window.Close();
        Check(closed, "exit");
        folder.Delete(true);
    }

    private static void Pump()
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static void Render(Window window, string name)
    {
        window.UpdateLayout();
        var visual = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)visual.ActualWidth, (int)visual.ActualHeight,
            96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        var background = new System.Windows.Media.DrawingVisual();
        using (var context = background.RenderOpen())
            context.DrawRectangle(window.Background, null, new Rect(visual.RenderSize));
        bitmap.Render(background);
        bitmap.Render(visual);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(AppContext.BaseDirectory, name + ".png"));
        png.Save(file);
    }

    [DllImport("user32", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowStation(string? name, int flags, int access, nint sa);
    [DllImport("user32", SetLastError = true)] private static extern bool SetProcessWindowStation(nint station);
    [DllImport("user32")] private static extern nint GetProcessWindowStation();
    [DllImport("user32", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern nint CreateDesktop(string name, string? device, nint mode, int flags, int access, nint sa);
    [DllImport("user32", SetLastError = true)] private static extern bool SetThreadDesktop(nint desktop);
    [DllImport("user32")] private static extern bool OpenClipboard(nint hwnd);
    [DllImport("user32")] private static extern bool CloseClipboard();
}

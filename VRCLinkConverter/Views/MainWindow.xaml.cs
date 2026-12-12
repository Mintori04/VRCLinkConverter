using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using VRCLinkConverter.ViewModels;

namespace VRCLinkConverter.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel main;
    private SettingsWindow? settings;
    public bool Exiting { get; set; }

    public MainWindow(MainViewModel main)
    {
        this.main = main;
        InitializeComponent();
        DataContext = main;
        main.PropertyChanged += (_, _) => Refresh();
        main.OpenSettings += () =>
        {
            settings = new(new SettingsViewModel(main)) { Owner = this };
            settings.ShowDialog();
            settings = null;
        };
        Refresh();
    }

    private void Refresh()
    {
        var active = main.Settings.Monitor;
        State.Text = active ? "클립보드 감시 중" : "자동 변환 꺼짐";
        Help.Text = active ? "YouTube 링크를 복사해 주세요." : "아래에서 직접 변환할 수 있습니다.";
        Dot.Fill = (Brush)FindResource(active ? "Success" : "Muted");
        Message.Foreground = (Brush)FindResource(main.Error ? "Danger" : "Success");
        CopyOriginal.IsEnabled = main.Original.Length > 0;
        CopyResult.IsEnabled = main.Converted.Length > 0;
    }

    public void Restore()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        (settings as Window ?? this).Activate();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!Exiting && main.Settings.HideOnClose)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        DarkCaption(this);
    }

    internal static void DarkCaption(Window window)
    {
        int dark = 1, color = 0x2C1817;
        var hwnd = new WindowInteropHelper(window).Handle;
        DwmSetWindowAttribute(hwnd, 20, ref dark, 4);
        DwmSetWindowAttribute(hwnd, 35, ref color, 4);
    }

    [DllImport("dwmapi")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
}

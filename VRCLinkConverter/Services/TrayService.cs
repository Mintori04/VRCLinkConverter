using Forms = System.Windows.Forms;
using VRCLinkConverter.ViewModels;

namespace VRCLinkConverter.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.ContextMenuStrip menu = new();
    private readonly Forms.NotifyIcon icon = new();
    private readonly MainViewModel main;
    private readonly Forms.ToolStripMenuItem toggle = new("자동 변환");

    public TrayService(MainViewModel main, Action show, Action exit)
    {
        this.main = main;
        menu.Items.Add("메인 창 열기", null, (_, _) => show());
        toggle.Click += (_, _) => main.Toggle();
        menu.Items.Add(toggle);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("종료", null, (_, _) => exit());
        icon.ContextMenuStrip = menu;
        icon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        icon.DoubleClick += (_, _) => show();
        main.SettingsChanged += Refresh;
        main.Notify += Notify;
        Refresh();
        icon.Visible = true;
    }

    private void Refresh()
    {
        toggle.Checked = main.Settings.Monitor;
        icon.Text = "VRC Link Converter · " + (toggle.Checked ? "감시 중" : "감시 꺼짐");
    }

    private void Notify() => icon.ShowBalloonTip(2500, "VRC Link Converter",
        "변환된 링크를 클립보드에 복사했습니다.", Forms.ToolTipIcon.Info);

    public void Dispose()
    {
        main.SettingsChanged -= Refresh;
        main.Notify -= Notify;
        icon.Visible = false;
        icon.Icon?.Dispose();
        icon.Dispose();
        menu.Dispose();
    }
}

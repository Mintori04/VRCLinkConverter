using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VRCLinkConverter.Models;
using VRCLinkConverter.Services;

namespace VRCLinkConverter.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ClipboardService clipboard;
    private readonly SettingsService store;
    public AppSettings Settings { get; private set; }
    public event Action? Notify;
    public event Action? SettingsChanged;
    public event Action? OpenSettings;

    [ObservableProperty] private string original = "";
    [ObservableProperty] private string converted = "";
    [ObservableProperty] private string status = "";
    [ObservableProperty] private bool error;

    public MainViewModel(ClipboardService clipboard, SettingsService? storage = null)
    {
        this.clipboard = clipboard;
        store = storage ?? new();
        Settings = store.Load(out var failed);
        if (failed) Report("설정을 읽지 못해 자동 변환을 껐습니다.", true);
        clipboard.Convert = text => LinkConverterService.Convert(text, Settings);
        clipboard.Converted += result =>
        {
            Original = result.Original;
            Converted = result.Converted;
            Success();
        };
        clipboard.Failed += () => Report("클립보드를 사용할 수 없습니다. 다시 복사해 주세요.", true);
    }

    public void Start()
    {
        if (!clipboard.Enable(Settings.Monitor))
        {
            Settings.Monitor = false;
            OnPropertyChanged(nameof(Settings));
            Report("감시를 시작하지 못했습니다. 다시 켜 주세요.", true);
        }
    }

    partial void OnOriginalChanged(string value)
    {
        Converted = "";
        Report("");
    }

    private void Report(string message, bool error = false)
    {
        Error = error;
        Status = message;
    }

    private void Success()
    {
        Report("변환된 링크를 클립보드에 복사했습니다.");
        if (Settings.Notify) Notify?.Invoke();
    }

    [RelayCommand]
    private async Task Paste()
    {
        if (await clipboard.Paste() is { Length: > 0 } text) Original = text.Trim();
        else Report("붙여넣을 텍스트를 읽을 수 없습니다.", true);
    }

    [RelayCommand]
    private async Task Convert()
    {
        if (LinkConverterService.Convert(Original, Settings) is not { } result)
        {
            Report("올바른 YouTube 영상 URL을 입력해 주세요.", true);
            return;
        }
        Converted = result.Converted;
        if (await clipboard.Copy(result.Converted)) Success();
        else Report("복사하지 못했습니다. 다시 시도해 주세요.", true);
    }

    [RelayCommand]
    private async Task Copy(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var success = await clipboard.Copy(value);
        Report(success ? (value == Original ? "원본 링크를 복사했습니다." : "변환된 링크를 복사했습니다.")
            : "복사하지 못했습니다. 다시 시도해 주세요.", !success);
    }

    [RelayCommand]
    private void ShowSettings() => OpenSettings?.Invoke();

    [RelayCommand]
    public void Toggle() => Apply(Settings with { Monitor = !Settings.Monitor });

    public bool Apply(AppSettings next)
    {
        if (!clipboard.Enable(next.Monitor))
        {
            Report("클립보드 감시 상태를 변경할 수 없습니다.", true);
            return false;
        }
        var startup = next.StartWithWindows != Settings.StartWithWindows;
        try
        {
            if (startup) StartupService.Set(next.StartWithWindows);
            store.Save(next);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException
            or System.Security.SecurityException)
        {
            clipboard.Enable(Settings.Monitor);
            if (startup)
            {
                try { StartupService.Set(Settings.StartWithWindows); }
                catch (Exception) { Report("Windows 시작 앱 설정을 확인해 주세요.", true); return false; }
            }
            Report("설정을 저장하지 못했습니다. 접근 권한을 확인해 주세요.", true);
            return false;
        }
        if (Settings.Server != next.Server || Settings.Rule != next.Rule) Converted = "";
        Settings = next;
        OnPropertyChanged(nameof(Settings));
        SettingsChanged?.Invoke();
        Report("설정을 저장했습니다.");
        return true;
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VRCLinkConverter.Models;
using VRCLinkConverter.Services;

namespace VRCLinkConverter.ViewModels;

public partial class SettingsViewModel(MainViewModel main) : ObservableObject
{
    [ObservableProperty] private AppSettings draft = main.Settings with { };
    [ObservableProperty] private string error = "";
    public bool Direct { get => Draft.Rule == LinkRule.Direct; set { if (value) Draft.Rule = LinkRule.Direct; } }
    public bool Guided { get => Draft.Rule == LinkRule.Guided; set { if (value) Draft.Rule = LinkRule.Guided; } }
    public bool Encoded { get => Draft.Rule == LinkRule.Encoded; set { if (value) Draft.Rule = LinkRule.Encoded; } }
    partial void OnDraftChanged(AppSettings value)
    {
        OnPropertyChanged(nameof(Direct));
        OnPropertyChanged(nameof(Guided));
        OnPropertyChanged(nameof(Encoded));
    }

    public event Action? Saved;

    [RelayCommand]
    private void Reset()
    {
        Draft = new();
        Error = "";
    }

    [RelayCommand]
    private void Save()
    {
        Draft.Server = Draft.Server.Trim();
        if (!LinkConverterService.ValidServer(Draft.Server))
        {
            Error = "주소는 HTTPS로 시작하고 = 또는 /로 끝나야 합니다.";
            return;
        }
        if (main.Apply(Draft)) Saved?.Invoke();
        else Error = main.Status;
    }
}

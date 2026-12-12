using System.Windows;
using VRCLinkConverter.ViewModels;

namespace VRCLinkConverter.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        SourceInitialized += (_, _) => MainWindow.DarkCaption(this);
        viewModel.Saved += Close;
    }
}

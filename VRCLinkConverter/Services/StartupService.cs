using Microsoft.Win32;

namespace VRCLinkConverter.Services;

public static class StartupService
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "VRCLinkConverter";

    public static void Set(bool enabled)
    {
        using var run = Registry.CurrentUser.CreateSubKey(Key);
        if (enabled) run.SetValue(Name, $"\"{Environment.ProcessPath}\" --tray");
        else run.DeleteValue(Name, false);
    }
}

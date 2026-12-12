using System.IO;
using System.Text.Json;
using VRCLinkConverter.Models;

namespace VRCLinkConverter.Services;

public sealed class SettingsService(string? directory = null)
{
    private readonly string file = Path.Combine(directory ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "VRCLinkConverter"), "settings.json");

    public AppSettings Load(out bool failed)
    {
        failed = false;
        if (!File.Exists(file)) return new();
        try
        {
            var data = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file));
            if (data != null && LinkConverterService.ValidServer(data.Server) && Enum.IsDefined(data.Rule))
                return data;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
        failed = true;
        return new() { Monitor = false };
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(file + ".tmp", file, true);
    }
}

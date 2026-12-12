namespace VRCLinkConverter.Models;

public enum LinkRule { Direct, Guided, Encoded }

public sealed record AppSettings
{
    public const string DefaultServer = "https://ksync.arcanescripts.com/custom/redir-url?videoUrl=";
    public string Server { get; set; } = DefaultServer;
    public LinkRule Rule { get; set; }
    public bool Monitor { get; set; } = true;
    public bool Notify { get; set; }
    public bool HideOnClose { get; set; } = true;
    public bool StartWithWindows { get; set; }
}

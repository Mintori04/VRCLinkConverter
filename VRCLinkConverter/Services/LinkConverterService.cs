using System.Text.RegularExpressions;
using VRCLinkConverter.Models;

namespace VRCLinkConverter.Services;

public static partial class LinkConverterService
{
    [GeneratedRegex(@"^[A-Za-z0-9_-]{11}$", RegexOptions.CultureInvariant)]
    private static partial Regex VideoId();

    private static bool IsYouTube(string host) =>
        host is "youtube.com" or "www.youtube.com" or "m.youtube.com" or "youtu.be";

    private static bool IsClean(string? value) => value is { Length: > 0 and <= 8192 }
        && !value.Any(c => char.IsControl(c) || char.IsWhiteSpace(c) || c == '\\');

    public static bool ValidServer(string? value) => IsClean(value)
        && Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.IsWellFormedOriginalString() && uri.Scheme == "https"
        && uri.UserInfo == "" && uri.Fragment == "" && !IsYouTube(uri.Host)
        && (uri.Query.EndsWith('=') || (uri.Query == "" && uri.AbsolutePath.EndsWith('/') && value!.EndsWith('/')));

    public static ConversionResult? Convert(string? text, AppSettings settings)
    {
        var input = text?.Trim();
        if (!IsClean(input) || !ValidServer(settings.Server)
            || !Uri.TryCreate(input, UriKind.Absolute, out var url)
            || url.Scheme is not ("https" or "http") || !url.IsDefaultPort
            || url.UserInfo != "" || !url.IsWellFormedOriginalString()
            || !IsYouTube(url.Host)) return null;

        var path = url.AbsolutePath.TrimEnd('/');
        if (path.Length == 0) return null;
        string? id = null;
        if (url.Host == "youtu.be")
            id = path[1..];
        else if (path == "/watch")
        {
            foreach (var item in url.Query.TrimStart('?').Split('&'))
            {
                if (!item.StartsWith("v=", StringComparison.Ordinal)) continue;
                if (id != null) return null;
                id = item[2..];
            }
        }
        else if (path.StartsWith("/shorts/", StringComparison.Ordinal)
                 || path.StartsWith("/live/", StringComparison.Ordinal))
            id = path[(path.IndexOf('/', 1) + 1)..];

        if (id == null || !VideoId().IsMatch(id)) return null;
        var payload = settings.Rule switch
        {
            LinkRule.Direct => input,
            LinkRule.Guided => string.Concat(Enumerable.Repeat("%20", 60))
                + "Paste%20the%20YouTube%20Link%20after%20the%20colon:" + input,
            LinkRule.Encoded => Uri.EscapeDataString(input),
            _ => null
        };
        return payload == null ? null : new(input, settings.Server + payload);
    }
}

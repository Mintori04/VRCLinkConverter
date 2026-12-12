using System.Runtime.InteropServices;
using System.Windows.Interop;
using VRCLinkConverter.Models;

namespace VRCLinkConverter.Services;

public sealed class ClipboardService : IDisposable
{
    private const uint UnicodeText = 13;
    private static readonly uint[] PrivacyFormats =
    [
        RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing"),
        RegisterClipboardFormat("CanIncludeInClipboardHistory"),
        RegisterClipboardFormat("CanUploadToCloudClipboard")
    ];

    // Leave explicit history and sync preferences intact, including unknown values.
    private static bool HasPrivacyPolicy() =>
        PrivacyFormats.Any(format => format == 0 || IsClipboardFormatAvailable(format));
    private HwndSource? source;
    private nint handle;
    private int generation;
    public bool Enabled { get; private set; }
    public Func<string, ConversionResult?>? Convert { get; set; }
    public event Action<ConversionResult>? Converted;
    public event Action? Failed;

    public void Attach(nint hwnd)
    {
        handle = hwnd;
        source = HwndSource.FromHwnd(hwnd);
        source.AddHook(Hook);
    }

    public bool Enable(bool enabled)
    {
        if (Enabled == enabled) return true;
        if (!(enabled ? AddClipboardFormatListener(handle) : RemoveClipboardFormatListener(handle)))
            return false;
        generation++;
        Enabled = enabled;
        return true;
    }

    private nint Hook(nint hwnd, int msg, nint w, nint l, ref bool handled)
    {
        if (msg == 0x031D && Enabled && GetClipboardOwner() != handle)
        {
            int ticket = ++generation;
            uint sequence = GetClipboardSequenceNumber();
            source!.Dispatcher.BeginInvoke(() => ProcessUpdate(ticket, sequence));
        }
        return 0;
    }

    private async void ProcessUpdate(int ticket, uint sequence)
    {
        if (ticket != generation) return;
        ConversionResult? result = null;
        var ok = await Access(() =>
        {
            // Check under the clipboard lock, including after any delayed retries.
            if (ticket != generation || sequence != GetClipboardSequenceNumber()
                || GetClipboardOwner() == handle || IsClipboardFormatAvailable(15)
                || IsClipboardFormatAvailable(2) || IsClipboardFormatAvailable(8)
                || HasPrivacyPolicy()) return;
            if (ReadText() is { } text && Convert?.Invoke(text) is { } match)
            {
                WriteText(match.Converted, text);
                result = match;
            }
        }, ticket);
        if (ticket != generation) return;
        if (!ok) Failed?.Invoke();
        else if (result != null) Converted?.Invoke(result);
    }

    public async Task<string?> Paste()
    {
        string? value = null;
        await Access(() => value = ReadText(), ++generation);
        return value;
    }

    public Task<bool> Copy(string value)
    {
        var sequence = GetClipboardSequenceNumber();
        return Access(() =>
        {
            // Never restore protected content as unmarked plain text.
            var backup = HasPrivacyPolicy() ? null : ReadText();
            WriteText(value, backup);
        }, ++generation, sequence);
    }

    private async Task<bool> Access(Action action, int ticket, uint? expectedSequence = null)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            if (ticket != generation || source == null) return false;
            if (OpenClipboard(handle))
            {
                try
                {
                    if (expectedSequence.HasValue && expectedSequence != GetClipboardSequenceNumber())
                        return false;
                    action();
                    return true;
                }
                catch (ExternalException) { return false; }
                finally { CloseClipboard(); }
            }
            await Task.Delay(20 * (attempt + 1));
        }
        return false;
    }

    private static string? ReadText()
    {
        if (!IsClipboardFormatAvailable(UnicodeText)) return null;
        var memory = GetClipboardData(UnicodeText);
        if (memory == 0) throw new ExternalException();
        var bytes = GlobalSize(memory);
        if (bytes < 2 || bytes > 65536) return null;
        var ptr = GlobalLock(memory);
        if (ptr == 0) throw new ExternalException();
        try
        {
            var text = Marshal.PtrToStringUni(ptr, (int)bytes / 2);
            int end = text.IndexOf('\0');
            return end >= 0 ? text[..end] : null;
        }
        finally { GlobalUnlock(memory); }
    }

    private static nint AllocateText(string value)
    {
        var memory = GlobalAlloc(0x42, (nuint)(value.Length + 1) * 2);
        if (memory == 0) throw new ExternalException();
        try
        {
            var ptr = GlobalLock(memory);
            if (ptr == 0) throw new ExternalException();
            try { Marshal.Copy((value + '\0').ToCharArray(), 0, ptr, value.Length + 1); }
            finally { GlobalUnlock(memory); }
            return memory;
        }
        catch
        {
            GlobalFree(memory);
            throw;
        }
    }

    private static void WriteText(string value, string? original)
    {
        // Allocate both buffers before clearing. Windows owns only accepted buffers.
        nint replacement = AllocateText(value), backup = 0;
        try
        {
            if (original != null) backup = AllocateText(original);
            if (!EmptyClipboard()) throw new ExternalException();
            if (SetClipboardData(UnicodeText, replacement) == 0)
            {
                if (backup != 0 && SetClipboardData(UnicodeText, backup) != 0) backup = 0;
                throw new ExternalException();
            }
            replacement = 0;
        }
        finally
        {
            if (replacement != 0) GlobalFree(replacement);
            if (backup != 0) GlobalFree(backup);
        }
    }

    public void Dispose()
    {
        generation++;
        Enable(false);
        source?.RemoveHook(Hook);
        source = null;
    }

    [DllImport("user32")] private static extern bool AddClipboardFormatListener(nint window);
    [DllImport("user32")] private static extern bool RemoveClipboardFormatListener(nint window);
    [DllImport("user32")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32")] private static extern nint GetClipboardOwner();
    [DllImport("user32")] private static extern bool OpenClipboard(nint window);
    [DllImport("user32")] private static extern bool CloseClipboard();
    [DllImport("user32")] private static extern bool EmptyClipboard();
    [DllImport("user32")] private static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern uint RegisterClipboardFormat(string name);
    [DllImport("user32")] private static extern nint GetClipboardData(uint format);
    [DllImport("user32")] private static extern nint SetClipboardData(uint format, nint memory);
    [DllImport("kernel32")] private static extern nint GlobalAlloc(uint flags, nuint size);
    [DllImport("kernel32")] private static extern nint GlobalLock(nint memory);
    [DllImport("kernel32")] private static extern bool GlobalUnlock(nint memory);
    [DllImport("kernel32")] private static extern nuint GlobalSize(nint memory);
    [DllImport("kernel32")] private static extern nint GlobalFree(nint memory);
}

using QueryCat.Backend.Core;

namespace QueryCat.Plugins.Clipboard.Clipboard;

/// <summary>
/// Provides clipboard access for the current platform.
/// </summary>
internal static class ClipboardService
{
    private static IClipboard? _instance;

    /// <summary>
    /// Clipboard implementation for the current operating system.
    /// </summary>
    public static IClipboard Instance => _instance ??= Create();

    private static IClipboard Create()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsClipboard();
        }
        if (OperatingSystem.IsMacOS())
        {
            return new MacOsClipboard();
        }
        if (OperatingSystem.IsLinux() || OperatingSystem.IsFreeBSD())
        {
            return new LinuxClipboard();
        }
        throw new QueryCatException("Clipboard is not supported on the current platform.");
    }
}

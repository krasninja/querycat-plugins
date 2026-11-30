using QueryCat.Backend.Core;

namespace QueryCat.Plugins.Clipboard.Clipboard;

/// <summary>
/// Linux clipboard implementation. Uses wl-clipboard on Wayland with fallback
/// to xclip or xsel on X11 (including XWayland).
/// </summary>
internal sealed class LinuxClipboard : IClipboard
{
    private const string MissingToolMessage =
        "Cannot find a clipboard utility. Install 'wl-clipboard' (Wayland) or 'xclip'/'xsel' (X11).";

    private static bool IsWayland =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));

    /// <inheritdoc />
    public async ValueTask<string?> GetTextAsync(CancellationToken cancellationToken = default)
    {
        foreach (var (fileName, arguments) in GetPasteCandidates())
        {
            var result = await ProcessUtils.TryRunAsync(fileName, arguments, cancellationToken: cancellationToken);
            if (result == null)
            {
                // The utility is not installed, try the next one.
                continue;
            }
            if (result.ExitCode == 0)
            {
                return result.StandardOutput;
            }
            if (IsEmptyClipboard(result.StandardError))
            {
                return null;
            }
            throw new QueryCatException($"{fileName} failed: {result.StandardError.Trim()}");
        }
        throw new QueryCatException(MissingToolMessage);
    }

    /// <inheritdoc />
    public async ValueTask SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        foreach (var (fileName, arguments) in GetCopyCandidates())
        {
            var result = await ProcessUtils.TryRunAsync(fileName, arguments, text, cancellationToken);
            if (result == null)
            {
                // The utility is not installed, try the next one.
                continue;
            }
            if (result.ExitCode == 0)
            {
                return;
            }
            throw new QueryCatException($"{fileName} failed: {result.StandardError.Trim()}");
        }
        throw new QueryCatException(MissingToolMessage);
    }

    private static IEnumerable<(string FileName, string[] Arguments)> GetPasteCandidates()
    {
        if (IsWayland)
        {
            yield return ("wl-paste", ["--no-newline"]);
        }
        yield return ("xclip", ["-selection", "clipboard", "-out"]);
        yield return ("xsel", ["--clipboard", "--output"]);
    }

    private static IEnumerable<(string FileName, string[] Arguments)> GetCopyCandidates()
    {
        if (IsWayland)
        {
            yield return ("wl-copy", ["--type", "text/plain;charset=utf-8"]);
        }
        yield return ("xclip", ["-selection", "clipboard", "-in"]);
        yield return ("xsel", ["--clipboard", "--input"]);
    }

    private static bool IsEmptyClipboard(string standardError)
    {
        // wl-paste: "There is nothing in the clipboard".
        // xclip: "Error: target STRING not available".
        return standardError.Contains("nothing in the clipboard", StringComparison.OrdinalIgnoreCase)
            || standardError.Contains("target STRING not available", StringComparison.OrdinalIgnoreCase);
    }
}

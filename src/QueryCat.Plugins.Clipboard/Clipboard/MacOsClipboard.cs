using System.Runtime.Versioning;
using QueryCat.Backend.Core;

namespace QueryCat.Plugins.Clipboard.Clipboard;

/// <summary>
/// macOS clipboard implementation based on the native pbcopy and pbpaste utilities.
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed class MacOsClipboard : IClipboard
{
    /// <inheritdoc />
    public async ValueTask<string?> GetTextAsync(CancellationToken cancellationToken = default)
    {
        var result = await ProcessUtils.TryRunAsync(
            "pbpaste", ["-Prefer", "txt"], cancellationToken: cancellationToken);
        if (result == null)
        {
            throw new QueryCatException("Cannot find the 'pbpaste' utility.");
        }
        if (result.ExitCode != 0)
        {
            throw new QueryCatException($"pbpaste failed: {result.StandardError.Trim()}");
        }
        return result.StandardOutput;
    }

    /// <inheritdoc />
    public async ValueTask SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        var result = await ProcessUtils.TryRunAsync("pbcopy", [], text, cancellationToken);
        if (result == null)
        {
            throw new QueryCatException("Cannot find the 'pbcopy' utility.");
        }
        if (result.ExitCode != 0)
        {
            throw new QueryCatException($"pbcopy failed: {result.StandardError.Trim()}");
        }
    }
}

namespace QueryCat.Plugins.Clipboard.Clipboard;

/// <summary>
/// Platform-specific clipboard implementation.
/// </summary>
internal interface IClipboard
{
    /// <summary>
    /// Get text from the clipboard. Returns null if the clipboard does not contain text.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Clipboard text or null.</returns>
    ValueTask<string?> GetTextAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Clear the clipboard and then put text into it.
    /// </summary>
    /// <param name="text">Text to copy.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask SetTextAsync(string text, CancellationToken cancellationToken = default);
}

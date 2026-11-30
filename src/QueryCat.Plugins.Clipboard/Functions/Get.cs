using System.ComponentModel;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Clipboard.Clipboard;

namespace QueryCat.Plugins.Clipboard.Functions;

internal static class Get
{
    [SafeFunction]
    [Description("Retrieves text data from the clipboard.")]
    [FunctionSignature("clipboard_get(): string")]
    public static async ValueTask<VariantValue> GetFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var text = await ClipboardService.Instance.GetTextAsync(cancellationToken);
        return new VariantValue(text);
    }
}

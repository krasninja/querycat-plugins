using System.ComponentModel;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Clipboard.Clipboard;

namespace QueryCat.Plugins.Clipboard.Functions;

internal static class Set
{
    [Description("Clears the clipboard and then adds text data to it.")]
    [FunctionSignature("clipboard_set(\"text\": string): void")]
    public static async ValueTask<VariantValue> SetFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var text = thread.Stack.Pop().AsString;
        await ClipboardService.Instance.SetTextAsync(text, cancellationToken);
        return VariantValue.Null;
    }
}

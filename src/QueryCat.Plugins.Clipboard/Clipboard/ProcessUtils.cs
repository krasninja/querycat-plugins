using System.ComponentModel;
using System.Diagnostics;

namespace QueryCat.Plugins.Clipboard.Clipboard;

/// <summary>
/// Helper to run external clipboard utilities.
/// </summary>
internal static class ProcessUtils
{
    /// <summary>
    /// Run the tool and return its result, or null if the tool is not installed.
    /// </summary>
    /// <param name="fileName">Executable name.</param>
    /// <param name="arguments">Command line arguments.</param>
    /// <param name="standardInput">Text to write to the standard input, or null.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Process result or null if the executable was not found.</returns>
    public static async ValueTask<ProcessResult?> TryRunAsync(
        string fileName,
        string[] arguments,
        string? standardInput = null,
        CancellationToken cancellationToken = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = standardInput != null,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            psi.ArgumentList.Add(argument);
        }

        Process? process;
        try
        {
            process = Process.Start(psi);
        }
        catch (Win32Exception)
        {
            // The utility is not installed.
            return null;
        }
        if (process == null)
        {
            return null;
        }

        using (process)
        {
            if (standardInput != null)
            {
                await process.StandardInput.WriteAsync(standardInput.AsMemory(), cancellationToken);
                process.StandardInput.Close();

                // Copy tools (wl-copy, xclip) fork a background daemon that serves the clipboard
                // and keeps the output pipes open. So do not wait for the streams on success,
                // the parent exit code is enough. On failure there is no daemon and the streams close.
                await process.WaitForExitAsync(cancellationToken);
                if (process.ExitCode == 0)
                {
                    return new ProcessResult(0, string.Empty, string.Empty);
                }
                return new ProcessResult(
                    process.ExitCode,
                    await process.StandardOutput.ReadToEndAsync(cancellationToken),
                    await process.StandardError.ReadToEndAsync(cancellationToken));
            }
            else
            {
                // Read concurrently with the process run to avoid deadlock on large output.
                var standardOutputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
                var standardErrorTask = process.StandardError.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);
                return new ProcessResult(process.ExitCode, await standardOutputTask, await standardErrorTask);
            }
        }
    }

    /// <summary>
    /// External process execution result.
    /// </summary>
    /// <param name="ExitCode">Process exit code.</param>
    /// <param name="StandardOutput">Standard output content.</param>
    /// <param name="StandardError">Standard error content.</param>
    public sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
}

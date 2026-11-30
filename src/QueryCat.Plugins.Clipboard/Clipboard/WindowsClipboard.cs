using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using QueryCat.Backend.Core;

namespace QueryCat.Plugins.Clipboard.Clipboard;

/// <summary>
/// Windows clipboard implementation based on the Win32 API.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsClipboard : IClipboard
{
    private const uint ClipboardFormatUnicodeText = 13; // CF_UNICODETEXT.
    private const uint GmemMoveable = 0x0002; // GMEM_MOVEABLE.
    private const int OpenRetryCount = 10;
    private const int OpenRetryDelayMilliseconds = 25;

    /// <inheritdoc />
    public ValueTask<string?> GetTextAsync(CancellationToken cancellationToken = default)
    {
        string? text = null;
        RunWithClipboard(() =>
        {
            if (!NativeMethods.IsClipboardFormatAvailable(ClipboardFormatUnicodeText))
            {
                return;
            }
            var handle = NativeMethods.GetClipboardData(ClipboardFormatUnicodeText);
            if (handle == IntPtr.Zero)
            {
                return;
            }
            var pointer = NativeMethods.GlobalLock(handle);
            if (pointer == IntPtr.Zero)
            {
                return;
            }
            try
            {
                text = Marshal.PtrToStringUni(pointer);
            }
            finally
            {
                NativeMethods.GlobalUnlock(handle);
            }
        });
        return ValueTask.FromResult(text);
    }

    /// <inheritdoc />
    public ValueTask SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        RunWithClipboard(() =>
        {
            if (!NativeMethods.EmptyClipboard())
            {
                throw new QueryCatException("Cannot clear the clipboard.", new Win32Exception(Marshal.GetLastWin32Error()));
            }
            var chars = (text + '\0').ToCharArray();
            var handle = NativeMethods.GlobalAlloc(GmemMoveable, (nuint)(chars.Length * sizeof(char)));
            if (handle == IntPtr.Zero)
            {
                throw new QueryCatException("Cannot allocate global memory.", new Win32Exception(Marshal.GetLastWin32Error()));
            }
            var pointer = NativeMethods.GlobalLock(handle);
            if (pointer == IntPtr.Zero)
            {
                NativeMethods.GlobalFree(handle);
                throw new QueryCatException("Cannot lock global memory.", new Win32Exception(Marshal.GetLastWin32Error()));
            }
            try
            {
                Marshal.Copy(chars, 0, pointer, chars.Length);
            }
            finally
            {
                NativeMethods.GlobalUnlock(handle);
            }
            if (NativeMethods.SetClipboardData(ClipboardFormatUnicodeText, handle) == IntPtr.Zero)
            {
                NativeMethods.GlobalFree(handle);
                throw new QueryCatException("Cannot set clipboard data.", new Win32Exception(Marshal.GetLastWin32Error()));
            }
            // On success the system owns the memory block, so do not free it.
        });
        return ValueTask.CompletedTask;
    }

    private static void RunWithClipboard(Action action)
    {
        // The clipboard can be temporarily opened by another process, so retry.
        var opened = false;
        var lastError = 0;
        for (var i = 0; i < OpenRetryCount && !opened; i++)
        {
            opened = NativeMethods.OpenClipboard(IntPtr.Zero);
            if (!opened)
            {
                lastError = Marshal.GetLastWin32Error();
                Thread.Sleep(OpenRetryDelayMilliseconds);
            }
        }
        if (!opened)
        {
            throw new QueryCatException("Cannot open the clipboard.", new Win32Exception(lastError));
        }
        try
        {
            action();
        }
        finally
        {
            NativeMethods.CloseClipboard();
        }
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool OpenClipboard(IntPtr hWndNewOwner);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseClipboard();

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EmptyClipboard();

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsClipboardFormatAvailable(uint format);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr GetClipboardData(uint uFormat);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GlobalAlloc(uint uFlags, nuint dwBytes);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GlobalLock(IntPtr hMem);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GlobalUnlock(IntPtr hMem);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GlobalFree(IntPtr hMem);
    }
}

# Clipboard Plugin for QueryCat

Copy text to and read text from the system clipboard.

- [Functions](Functions.md)
- [Changelog](CHANGELOG.md)

## Platform Support

| Platform | Implementation | Requirements |
| --- | --- | --- |
| Windows | Win32 API (`CF_UNICODETEXT`) | None. |
| macOS | `pbcopy` / `pbpaste` | None (bundled with macOS). |
| Linux (Wayland) | `wl-copy` / `wl-paste` | [wl-clipboard](https://github.com/bugaevc/wl-clipboard) package. |
| Linux (X11) | `xclip` or `xsel` | `xclip` or `xsel` package. |

On Linux the plugin prefers Wayland tools when `WAYLAND_DISPLAY` is set and falls back
to X11 tools (which also work under XWayland). If no clipboard utility is found, a
descriptive error is raised.

## Usage

```sql
-- Copy text to the clipboard.
select clipboard_set('Hello, world!');

-- Read text from the clipboard.
select clipboard_get();
```

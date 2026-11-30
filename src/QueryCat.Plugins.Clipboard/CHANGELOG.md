# Changelog

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.5.0]

- Remove the outdated TextCopy dependency, clipboard access is now implemented in the plugin.
- Windows: use the Win32 clipboard API directly.
- macOS: use the native pbcopy/pbpaste utilities.
- Linux: support Wayland (wl-clipboard) with fallback to X11 (xclip or xsel).
- Target .NET 10.

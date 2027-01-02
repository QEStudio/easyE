# easyE

A desktop GUI client for Windows, Linux and macOS, built on
[EasyTier](https://github.com/EasyTier/EasyTier). Forked from
[v2rayN](https://github.com/2dust/v2rayN) by 2dust and trimmed down to a
single-purpose build: it only handles `easytier://` nodes and runs them with
`easytier-core`.

[![Release](https://img.shields.io/github/v/release/QEStudio/easyE?logo=github&label=Release)](https://github.com/QEStudio/easyE/releases)

## What is different from upstream v2rayN

- Nodes are imported from `easytier://` subscription lines (one node per
  device). Other proxy protocols (VMess, VLESS, Shadowsocks, Trojan,
  Hysteria2, WireGuard, ...) are not offered any more.
- The client config is generated for `easytier-core` directly, including
  TUN mode (`no_tun = false`) and `[secure_mode]` for per-device secrets.
- The app itself is renamed to easyE: display name, executable, installers
  and self-update source all point at this repository. Internal layout was
  renamed along with it, so this fork no longer tracks upstream v2rayN —
  UI changes are picked by hand when needed.

Releases ship with the `easytier-core` binary from our modified EasyTier
fork ([QEStudio/EasyTier](https://github.com/QEStudio/EasyTier)) for your
platform under `bin/easytier/` (on Windows including `wintun.dll` and the
WinDivert files TUN needs), and the GUI can update that core from the
fork's releases too. (macOS-ARM64 is not published by the fork yet, so
that one asset still comes from upstream EasyTier.) If you use a custom easytier-core build, just replace the
file in `bin/easytier/`.

TUN mode needs administrator/root rights, the same as with other cores:
run the app as administrator on Windows, and enter your password when the
GUI asks on Linux/macOS. On macOS an unsigned download may need a
right-click → Open on first launch.

## Download

From [Releases](https://github.com/QEStudio/easyE/releases).

## Supported platforms

| Platform | x64 | x86 | arm64 |
| --- | --- | --- | --- |
| Windows | ✅ | ✅ | ✅ |
| Linux | ✅ | - | ✅ |
| macOS | ✅ | - | ✅ |

## License

GPL-3.0, see [LICENSE](LICENSE). Original work copyright © 2dust and
contributors; this fork is maintained by QEStudio.

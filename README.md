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

`easytier-core` is not bundled yet: put the binary for your platform under
`bin/easytier/` next to the app (the directory the GUI looks into for cores).
TUN mode needs administrator/root rights, the same as with other cores.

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

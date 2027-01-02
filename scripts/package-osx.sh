#!/bin/bash

set -e

Arch="$1"
OutputPath="$2"
Version="$3"

FileName="v2rayN-${Arch}.zip"
wget -nv -O "$FileName" "https://github.com/2dust/v2rayN-core-bin/raw/refs/heads/master/$FileName"
ExtractDir="$(mktemp -d)"
trap 'rm -rf "$ExtractDir"' EXIT
7z x "$FileName" "-o$ExtractDir"
mkdir -p "$OutputPath"
cp -rf "$ExtractDir/v2rayN-${Arch}/"* "$OutputPath"

# easytier-core is not part of the upstream core bundle, fetch it from our
# modified fork (QEStudio/EasyTier), falling back to upstream EasyTier for
# assets the fork does not publish yet (currently macos-aarch64).
case "$Arch" in
  *arm64) EasytierArch="aarch64" ;;
  *)      EasytierArch="x86_64" ;;
esac
EasytierVer="${EASYTIER_VER:-}"
if [[ -z "$EasytierVer" ]]; then
  EasytierVer="$(curl -fsSL https://api.github.com/repos/QEStudio/EasyTier/releases/latest | grep -Eo '"tag_name":\s*"v[^"]+"' | sed -E 's/.*"v([^"]+)".*/\1/' | head -n1)"
fi
if ! wget -nv -O "$ExtractDir/easytier.zip" "https://github.com/QEStudio/EasyTier/releases/download/v${EasytierVer}/easytier-macos-${EasytierArch}-v${EasytierVer}.zip"; then
  EtVerUpstream="$(printf '%s' "$EasytierVer" | sed -E 's/-dmp\.[0-9]+$//')"
  wget -nv -O "$ExtractDir/easytier.zip" "https://github.com/EasyTier/EasyTier/releases/download/v${EtVerUpstream}/easytier-macos-${EasytierArch}-v${EtVerUpstream}.zip"
fi
7z x "$ExtractDir/easytier.zip" "-o$ExtractDir/easytier"
mkdir -p "$OutputPath/bin/easytier"
install -m 755 "$ExtractDir/easytier/easytier-macos-${EasytierArch}/easytier-core" "$OutputPath/bin/easytier/easytier-core"

PackagePath="easyE-Package-${Arch}"
mkdir -p "$PackagePath/easyE.app/Contents/Resources"
cp -rf "$OutputPath" "$PackagePath/easyE.app/Contents/MacOS"
cp -f "$PackagePath/easyE.app/Contents/MacOS/easyE.icns" "$PackagePath/easyE.app/Contents/Resources/AppIcon.icns"
echo "When this file exists, app will not store configs under this folder" > "$PackagePath/easyE.app/Contents/MacOS/NotStoreConfigHere.txt"
chmod +x "$PackagePath/easyE.app/Contents/MacOS/easyE"

cat >"$PackagePath/easyE.app/Contents/Info.plist" <<-EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleDevelopmentRegion</key>
  <string>en</string>
  <key>CFBundleLocalizations</key>
  <array>
    <string>zh-Hans</string>
    <string>zh-Hant</string>
    <string>en</string>
    <string>fa</string>
    <string>fr</string>
    <string>ru</string>
    <string>hu</string>
  </array>
  <key>CFBundleDisplayName</key>
  <string>easyE</string>
  <key>CFBundleExecutable</key>
  <string>easyE</string>
  <key>CFBundleIconFile</key>
  <string>AppIcon</string>
  <key>CFBundleIconName</key>
  <string>AppIcon</string>
  <key>CFBundleIdentifier</key>
  <string>com.qestudio.easyE</string>
  <key>CFBundleName</key>
  <string>easyE</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleShortVersionString</key>
  <string>${Version}</string>
  <key>CSResourcesFileMapped</key>
  <true/>
  <key>NSHighResolutionCapable</key>
  <true/>
  <key>NSLocalNetworkUsageDescription</key>
  <string>easyE needs local network access to connect to devices and services on your network, such as a self-hosted subscription server, router, or NAS.</string>
  <key>LSMinimumSystemVersion</key>
  <string>13.6</string>
</dict>
</plist>
EOF

create-dmg \
    --volname "easyE Installer" \
    --window-size 700 420 \
    --icon-size 100 \
    --icon "easyE.app" 160 185 \
    --hide-extension "easyE.app" \
    --app-drop-link 500 185 \
    "easyE-${Arch}.dmg" \
    "$PackagePath/easyE.app"

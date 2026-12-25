#!/bin/bash
# Makes what people download out of the finished program, so that nobody needs a terminal:
#   pack.sh mac <program> <folder>      OwOCraft-mac.zip with "OwO Craft.app", and OwOCraft-mac, the program in it (only on a Mac: it needs codesign and ditto)
#   pack.sh linux <program> <folder>    OwOCraft-linux.tar.gz (a tar keeps the mark that this is a program), and OwOCraft-linux
# The two without an ending are what the program downloads when it updates itself.
set -e
here="$(cd "$(dirname "$0")" && pwd)"; mkdir -p "$3"; out="$(cd "$3" && pwd)"; v=$(sed -n 's/.*Mine = "\([0-9.]*\)".*/\1/p' "$here/../Core.cs" | tail -1); tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
if [ "$1" = linux ]; then
    mkdir "$tmp/OwOCraft"; cp "$2" "$tmp/OwOCraft/OwOCraft"; chmod 755 "$tmp/OwOCraft/OwOCraft"; tar -C "$tmp" --owner=0 --group=0 -czf "$out/OwOCraft-linux.tar.gz" OwOCraft; cp "$tmp/OwOCraft/OwOCraft" "$out/OwOCraft-linux"; exit
fi
app="$tmp/OwO Craft.app"; mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"; cp "$2" "$app/Contents/MacOS/OwOCraft"; chmod 755 "$app/Contents/MacOS/OwOCraft"; cp "$here/icon.icns" "$app/Contents/Resources/"
cat > "$app/Contents/Info.plist" <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>OwO Craft</string>
<key>CFBundleIdentifier</key><string>io.github.medarrow.owocraft</string>
<key>CFBundleExecutable</key><string>OwOCraft</string>
<key>CFBundleIconFile</key><string>icon</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>$v</string>
<key>CFBundleVersion</key><string>$v</string>
<key>LSMinimumSystemVersion</key><string>12.0</string>
<key>LSUIElement</key><true/>
</dict></plist>
P
codesign --force --sign - "$app"; codesign --verify --strict "$app"
rm -f "$out/OwOCraft-mac.zip"; ditto -c -k --keepParent "$app" "$out/OwOCraft-mac.zip"; cp "$app/Contents/MacOS/OwOCraft" "$out/OwOCraft-mac"

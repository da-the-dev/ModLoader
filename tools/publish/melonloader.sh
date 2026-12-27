#!/usr/bin/env bash
# Unpacks the MelonLoader that players get into the folder given, after checking it against the installer's hash.
set -euo pipefail
installer="installer/Install ModLoader.bat"
url=$(sed -n 's/^set "MELON_URL=\(.*\)"\r\{0,1\}$/\1/p' "$installer")
hash=$(sed -n 's/^set "MELON_SHA256=\(.*\)"\r\{0,1\}$/\1/p' "$installer")
download="${RUNNER_TEMP:-/tmp}/MelonLoader.zip"
curl -L --fail --silent --show-error --output "$download" "$url"
echo "$hash  $download" | sha256sum --check --quiet
unzip -q -o "$download" 'MelonLoader/net6/*' -d "$1"

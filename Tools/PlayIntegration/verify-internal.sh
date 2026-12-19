#!/bin/bash
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
bundle="${1:?Path to internal AAB}"
project="${2:?Numeric Play Games project ID}"
jdk="${JAVA_HOME:-$HOME/Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer/OpenJDK}"
bash Tools/Signing/verify-upload.sh "$bundle"
tmp=$(mktemp -d)
manifest="$tmp/manifest.xml"
trap 'rm -f "$manifest" "$tmp/check.apks" "$tmp/check.apk"; rmdir "$tmp"' EXIT
"$jdk/bin/java" -jar "$jdk/../Tools/bundletool-all-1.17.2.jar" dump manifest --bundle="$bundle" --module=base > "$manifest"
python3 -B Tools/PlayIntegration/CheckInternal.py "$bundle" "$manifest" "$project" --code "${3:-2}"
"$jdk/bin/java" -jar "$jdk/../Tools/bundletool-all-1.17.2.jar" build-apks \
    --bundle="$bundle" --mode=universal --output="$tmp/check.apks"
unzip -p "$tmp/check.apks" universal.apk > "$tmp/check.apk"
"${ANDROID_HOME:-$HOME/Library/Android/sdk}/build-tools/36.0.0/aapt" dump xmltree "$tmp/check.apk" AndroidManifest.xml |
    grep -F -A1 '"com.google.android.gms.games.APP_ID"' |
    grep -F "android:value(0x01010024)=\"$project\""

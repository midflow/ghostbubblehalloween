#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
d="$PWD/Builds/G05"
host="$PWD/Builds/G04/sdk"
E="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1"
export JAVA_HOME="$E/PlaybackEngines/AndroidPlayer/OpenJDK" ANDROID_HOME="$HOME/Library/Android/sdk"
export GB_QA05=1 GB_EXPORT="$d/probe" GB_VARIANT=probe
unset GB_INTERNAL_PGS_ID GB_TEST_CHECKOUT GB_PRODUCTION_FREE GB_PRODUCTION_COMMERCE GB_PLAYER_PREVIEW GB_COMMERCE_QA
mkdir -p "$d"
df -h .
[[ "$(df -k . | tail -1 | awk '{print $4}')" -gt 31457280 ]]
[[ ! -L "$host" && ! -e "$host/Assets/Resources/PlayGamesSettings.asset" && ! -e "$GB_EXPORT" ]]
python3 Tools/GBA04/prepare.py
python3 Tools/GBA04/verify.py
cp Tools/GBA05/QaGuide.cs "$host/Assets/"
cp Tools/PlayIntegration/ReleaseExport.cs "$host/Assets/Editor/"
settings="$host/ProjectSettings/ProjectSettings.asset"
cp "$settings" "$d/original.settings"
trap 'cp "$d/original.settings" "$settings"' EXIT
before=$(shasum -a 256 ProjectSettings/ProjectSettings.asset)
"$E/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath "$host" -buildTarget Android -executeMethod VisualExport.Run -logFile "$d/export.log"
grep '^GB_RELEASE probe' "$d/export.log"
[[ "$before" == "$(shasum -a 256 ProjectSettings/ProjectSettings.asset)" ]]
python3 -B Tools/PlayIntegration/FinishRelease.py "$GB_EXPORT" probe
apk="$GB_EXPORT/launcher/build/outputs/apk/release/launcher-release.apk"
t="$ANDROID_HOME/build-tools/36.0.0"
"$t/apksigner" verify --verbose "$apk"
"$t/zipalign" -c -P 16 4 "$apk"
"$t/aapt" dump badging "$apk" > "$d/badging.txt"
grep "^package: name='com.midflow.ghostbubble.qa' versionCode='12'" "$d/badging.txt"
grep "^application-label:'Ghost Bubble QA'" "$d/badging.txt"
grep "native-code: 'arm64-v8a'" "$d/badging.txt"
"$t/aapt" dump xmltree "$apk" AndroidManifest.xml > "$d/manifest.txt"
if grep -E 'com.google.android.gms.games.APP_ID|com.google.android.gms.games.provider.PlayGamesInitProvider' "$d/manifest.txt"; then exit 1; fi
grep 'ca-app-pub-3940256099942544~3347511713' "$d/manifest.txt"
cp "$apk" "$d/GhostBubbleQA.apk"
shasum -a 256 "$d/GhostBubbleQA.apk"

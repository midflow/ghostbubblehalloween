#!/bin/bash
# Build only. No store upload, service activation or changes to the working Unity project.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
sdk="${1:?Existing isolated Play host}"
out="${2:?Fresh absolute output directory under Builds}"
[[ "$out" == "$PWD"/Builds/* && ! -e "$out" && "${GB_INTERNAL_PGS_ID:-}" =~ ^[1-9][0-9]{5,18}$ ]]
export GB_PRODUCTION_FREE=1 GB_PLAYER_PREVIEW=0 GB_COMMERCE_QA=0 GB_TEST_CHECKOUT=0
source Tools/PlayIntegration/StageAndroid.sh
stageAndroidHost
stagePlayerServices
E="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1"
export JAVA_HOME="$E/PlaybackEngines/AndroidPlayer/OpenJDK" ANDROID_HOME="$HOME/Library/Android/sdk"
export GB_VARIANT=upload GB_EXPORT="$out/upload"
"$E/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath "$host" -buildTarget Android \
    -executeMethod ReleaseExport.Run -logFile "$out/export.log"
grep '^GB_RELEASE upload' "$out/export.log"
if grep -q 'Script attached to.*is missing' "$out/export.log"; then exit 1; fi
# Align the launcher label without changing the Unity save identity.
strings="$GB_EXPORT/launcher/src/main/res/values/strings.xml"
grep -q '<string name="app_name">Ghost Bubble Halloween Shooter</string>' "$strings"
sed -i '' 's|<string name="app_name">Ghost Bubble Halloween Shooter</string>|<string name="app_name">Ghost Bubble Adventure</string>|' "$strings"
python3 -B "$tools/FinishRelease.py" "$GB_EXPORT" upload
grep -F 'com.google.android.gms:play-services-games-v2:' "$GB_EXPORT/graph.txt"
if grep -E 'com.android.billingclient:|com.google.android.gms:play-services-ads:|com.google.android.ump:| FAILED' "$GB_EXPORT/graph.txt"; then
    echo 'Unexpected production dependency' >&2
    exit 1
fi

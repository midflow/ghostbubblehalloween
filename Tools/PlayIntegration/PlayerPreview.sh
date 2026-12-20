#!/bin/bash
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
sdk="${1:?Existing isolated Play host}"
out="${2:?Fresh absolute output directory}"
[[ "$out" = /* && ! -e "$out" && "${GB_INTERNAL_PGS_ID:-}" =~ ^[1-9][0-9]{5,18}$ ]]
host="$out/sdk"
tools=Tools/PlayIntegration
mkdir -p "$host/Tools"
cp -R Assets Packages ProjectSettings docs "$host/"
mkdir -p "$host/Assets/Editor"
cp -R Tools/Campaign "$host/Tools/"
cp -R "$sdk"/Assets/{GooglePlayGames,GooglePlayGames.meta,ExternalDependencyManager,ExternalDependencyManager.meta} "$host/Assets/"
android="$host/Assets/Plugins/Android"
cp "$sdk"/Assets/Plugins/Android/{mainTemplate.gradle*,settingsTemplate.gradle*,gradleTemplate.properties*} "$android/"
lib="$android/GooglePlayGamesManifest.androidlib"
mkdir "$lib"
cp "$sdk/Assets/Plugins/Android/GooglePlayGamesManifest.androidlib/project.properties" "$lib/"
sed '/^dependencies/,$d' "$tools/Guest.gradle" > "$lib/build.gradle"
sed '/^<!--/d;/<meta-data/d' "$tools/GuestManifest.xml" > "$lib/AndroidManifest.xml"
cp "$tools"/{PlayerBridge,PlayServices}.cs "$host/Assets/"
cp "$tools"/{GuestBuild,ReleaseExport}.cs "$host/Assets/Editor/"
python3 - "$host/Packages/manifest.json" <<'PY'
import json,sys
from pathlib import Path
p=Path(sys.argv[1])
m=json.loads(p.read_text())
assert 'com.unity.purchasing' not in m['dependencies']
m['dependencies']['com.unity.modules.unitywebrequesttexture']='1.0.0'
p.write_text(json.dumps(m,indent=2))
PY
E="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1"
export JAVA_HOME="$E/PlaybackEngines/AndroidPlayer/OpenJDK" ANDROID_HOME="$HOME/Library/Android/sdk"
export GB_VARIANT=upload GB_EXPORT="$out/upload" GB_PLAYER_PREVIEW=1 GB_TEST_CHECKOUT=0
editor=("$E/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath "$host" -buildTarget Android)
"${editor[@]}" -executeMethod ProgressChecks.Run -logFile "$out/tests.log"
grep 'PROGRESS_CHECKS passed' "$out/tests.log"
"${editor[@]}" -executeMethod ReleaseExport.Run -logFile "$out/export.log"
grep '^GB_RELEASE upload' "$out/export.log"
if grep -q 'Script attached to.*is missing' "$out/export.log"; then exit 1; fi
python3 -B "$tools/FinishRelease.py" "$GB_EXPORT" upload
grep -F 'com.google.android.gms:play-services-games-v2:' "$GB_EXPORT/graph.txt"
if grep -E 'com.android.billingclient:|com.google.android.gms:play-services-ads|com.google.android.ump:| FAILED' "$GB_EXPORT/graph.txt"; then
    echo 'Unexpected dependency in player preview' >&2
    exit 1
fi
bash "$tools/verify-internal.sh" "$GB_EXPORT/launcher/build/outputs/bundle/release/launcher-release.aab" "$GB_INTERNAL_PGS_ID" 4 > "$out/verify.log" 2>&1

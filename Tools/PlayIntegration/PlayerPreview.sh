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
export GB_COMMERCE_QA="${GB_COMMERCE_QA:-0}"
if [[ "$GB_COMMERCE_QA" == 1 ]]; then
    mkdir -p "$lib/src/main/java/com/midflow/qa" "$host/Assets/Resources"
    cp "$sdk/Assets/Plugins/Android/GooglePlayGamesManifest.androidlib/project.properties" "$lib/"
    cp "$tools/Guest.gradle" "$lib/build.gradle"
    cp "$tools/GuestManifest.xml" "$lib/AndroidManifest.xml"
    cp "$tools/GuestAds.java" "$lib/src/main/java/com/midflow/qa/"
    cp "$tools"/{AdPolicy,PlayBridge,PlayCatalog,PlayWallet,PlayServices,PlayPublishing}.cs "$host/Assets/"
    cp "$tools"/{GuestBuild,ReleaseExport,IntegrationChecks}.cs "$host/Assets/Editor/"
    cp "$sdk/Assets/Resources/BillingMode.json" "$host/Assets/Resources/"
    cp "$sdk/Packages/"{manifest.json,packages-lock.json} "$host/Packages/"
    grep -F '"com.unity.purchasing": "5.6.2"' "$host/Packages/manifest.json"
else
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
fi
E="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1"
export JAVA_HOME="$E/PlaybackEngines/AndroidPlayer/OpenJDK" ANDROID_HOME="$HOME/Library/Android/sdk"
export GB_VARIANT=upload GB_EXPORT="$out/upload" GB_PLAYER_PREVIEW=1 GB_TEST_CHECKOUT=0
editor=("$E/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath "$host" -buildTarget Android)
code=4
if [[ "$GB_COMMERCE_QA" == 1 ]]; then
    code=8
    export GB_PLAYER_PREVIEW=0 GB_TEST_CHECKOUT=1
    "${editor[@]}" -executeMethod IntegrationChecks.Run -campaignSeed 1729 -logFile "$out/tests.log"
    grep 'GB_COMMERCE recovery' "$out/tests.log"
    grep 'GB_AID_CHECK' "$out/tests.log"
    grep 'GB_CONFIRM_GUARD' "$out/tests.log"
    grep 'GB_VOID_CHECK simulated' "$out/tests.log"
    grep 'GB_WALLET_UI localized' "$out/tests.log"
    grep 'PLAY_HOST_CHECKS passed' "$out/tests.log"
else
"${editor[@]}" -executeMethod ProgressChecks.Run -logFile "$out/tests.log"
grep 'PROGRESS_CHECKS passed' "$out/tests.log"
fi
"${editor[@]}" -executeMethod ReleaseExport.Run -logFile "$out/export.log"
grep '^GB_RELEASE upload' "$out/export.log"
if grep -q 'Script attached to.*is missing' "$out/export.log"; then exit 1; fi
python3 -B "$tools/FinishRelease.py" "$GB_EXPORT" upload
grep -F 'com.google.android.gms:play-services-games-v2:' "$GB_EXPORT/graph.txt"
if [[ "$code" == 8 ]]; then
    grep -F 'com.android.billingclient:billing:' "$GB_EXPORT/graph.txt"
    grep -F 'com.google.android.gms:play-services-ads:' "$GB_EXPORT/graph.txt"
    if grep -F ' FAILED' "$GB_EXPORT/graph.txt"; then exit 1; fi
elif grep -E 'com.android.billingclient:|com.google.android.gms:play-services-ads|com.google.android.ump:| FAILED' "$GB_EXPORT/graph.txt"; then
    echo 'Unexpected dependency in player preview' >&2
    exit 1
fi
bash "$tools/verify-internal.sh" "$GB_EXPORT/launcher/build/outputs/bundle/release/launcher-release.aab" "$GB_INTERNAL_PGS_ID" "$code" > "$out/verify.log" 2>&1

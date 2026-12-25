#!/bin/bash
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
sdk="${1:?existing SDK host}"
out="${2:?new absolute output under Builds}"
[[ "$out" == "$PWD"/Builds/* && ! -e "$out" ]]
[[ "$(df -k . | tail -1 | awk '{print $4}')" -gt 31457280 ]]
unset GB_G09G_ART GB_INTERNAL_TET GB_INTERNAL_RC GB_INTERNAL_PGS_ID GB_TEST_CHECKOUT GB_PRODUCTION_FREE GB_PRODUCTION_COMMERCE GB_PLAYER_PREVIEW GB_COMMERCE_QA
export GB_QA05=1 GB_EXPORT="$out/probe" GB_VARIANT=probe
E="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1"
export JAVA_HOME="$E/PlaybackEngines/AndroidPlayer/OpenJDK" ANDROID_HOME="$HOME/Library/Android/sdk"
source Tools/PlayIntegration/StageAndroid.sh
stageAndroidHost
mkdir -p "$lib/src/main/java/com/midflow/qa" "$host/Assets/Resources"
cp "$sdk/Assets/Plugins/Android/GooglePlayGamesManifest.androidlib/project.properties" "$lib/"
cp "$tools/Guest.gradle" "$lib/build.gradle"
cp "$tools/GuestManifest.xml" "$lib/AndroidManifest.xml"
cp "$tools/GuestAds.java" "$lib/src/main/java/com/midflow/qa/"
cp "$tools"/{AdPolicy,PlayBridge,PlayCatalog,PlayWallet,PlayServices,PlayPublishing}.cs "$host/Assets/"
cp "$tools"/{GuestBuild,ReleaseExport,IntegrationChecks}.cs "$host/Assets/Editor/"
cp "$sdk/Assets/Resources/BillingMode.json" "$host/Assets/Resources/"
cp "$sdk/Packages/"{manifest.json,packages-lock.json} "$host/Packages/"
python3 -B Tools/GBA08/artwork.py install "${3:?verified GBA08 art directory}" "$host"
cp Tools/GBA08/{CupProbe,QaGuide,PairProbe}.cs "$host/Assets/"
if [[ -n "${4:-}" ]]; then
    if [[ -n "${5:-}" ]]; then
        export GB_G09G_ART=1
        python3 -B Tools/GBA09/festival.py "$5" "$4" "$host"
    else
        python3 -B Tools/GBA09/tet_art.py qa "$4" "$host"
    fi
    export GB_QA_TET=1
else
    unset GB_QA_TET
fi
d="$out"
"$E/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath "$host" -buildTarget Android -executeMethod ReleaseArt.Run -logFile "$d/export.log"
grep '^GB_RELEASE probe' "$d/export.log"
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
python3 -B Tools/GBA08/audit_player.py "$d/GhostBubbleQA.apk"

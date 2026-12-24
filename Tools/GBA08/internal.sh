#!/bin/bash
# Build only. No store upload, service activation or changes to the working Unity project.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
sdk="${1:?Existing isolated Play host}"
out="${2:?Fresh absolute output directory under Builds}"
[[ "$out" == "$PWD"/Builds/* && ! -e "$out" && "$out" != */../* ]]
[[ "$(df -k . | tail -1 | awk '{print $4}')" -gt 31457280 ]]
unset GB_G09G_ART GB_INTERNAL_TET GB_QA_TET GB_QA05 GB_PLAYER_PREVIEW GB_PRODUCTION_COMMERCE GB_PRODUCTION_FREE
project=$(strings "$sdk/Assets/Resources/PlayGamesSettings.asset" | grep -E '^[1-9][0-9]{5,18}$')
[[ "$project" =~ ^[1-9][0-9]{5,18}$ ]]
export GB_INTERNAL_PGS_ID="$project" GB_INTERNAL_RC=1 GB_COMMERCE_QA=1 GB_TEST_CHECKOUT=1
source Tools/PlayIntegration/StageAndroid.sh
stageAndroidHost
python3 -B Tools/GBA08/artwork.py install "${3:?Verified GBA08 art directory}" "$host"
mkdir -p "$lib/src/main/java/com/midflow/qa" "$host/Assets/Resources"
cp "$sdk/Assets/Plugins/Android/GooglePlayGamesManifest.androidlib/project.properties" "$lib/"
cp "$tools/Guest.gradle" "$lib/build.gradle"
cp "$tools"/{AdPolicy,PlayBridge,PlayCatalog,PlayWallet,PlayServices,PlayPublishing}.cs "$host/Assets/"
cp "$tools"/{GuestBuild,ReleaseExport}.cs "$host/Assets/Editor/"
cp "$sdk/Assets/Resources/BillingMode.json" "$host/Assets/Resources/"
cp "$sdk/Packages/"{manifest.json,packages-lock.json} "$host/Packages/"
grep -F '"com.unity.purchasing": "5.6.2"' "$host/Packages/manifest.json"
# Use the installed game's app identity for UMP, and only Google's demo units for delivery.
cp "$tools/GuestAds.java" "$lib/src/main/java/com/midflow/qa/"
python3 -B Tools/GBA08/internal_manifest.py "$sdk" "$lib/AndroidManifest.xml"
if [[ -n "${4:-}" ]]; then
    export GB_INTERNAL_TET=1 GB_QA_TET=1
    if [[ -n "${5:-}" ]]; then
        export GB_G09G_ART=1
        python3 -B Tools/GBA09/check_offer.py
        python3 -B Tools/GBA09/festival.py "$5" "$4" "$host"
    else
        python3 -B Tools/GBA09/tet_art.py qa "$4" "$host"
    fi
    python3 -B Tools/GBA09/stage_store.py "$sdk" "$host"
fi
E="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1"
export JAVA_HOME="$E/PlaybackEngines/AndroidPlayer/OpenJDK" ANDROID_HOME="$HOME/Library/Android/sdk"
export GB_VARIANT=upload GB_EXPORT="$out/upload"
if [[ "${GB_INTERNAL_TET:-}" == 1 ]]; then
    "$E/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath "$host" -buildTarget Android \
        -executeMethod SeasonStoreChecks.Run -logFile "$out/season.log"
    grep '^TET_STORE_CHECKS passed' "$out/season.log"
fi
"$E/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath "$host" -buildTarget Android \
    -executeMethod ReleaseArt.Run -logFile "$out/export.log"
grep '^GB_RELEASE upload' "$out/export.log"
if grep -q 'Script attached to.*is missing' "$out/export.log"; then exit 1; fi
# Align the launcher label without changing the Unity save identity.
strings="$GB_EXPORT/launcher/src/main/res/values/strings.xml"
grep -q '<string name="app_name">Ghost Bubble Halloween Shooter</string>' "$strings"
sed -i '' 's|<string name="app_name">Ghost Bubble Halloween Shooter</string>|<string name="app_name">Ghost Bubble Adventure</string>|' "$strings"
python3 -B "$tools/FinishRelease.py" "$GB_EXPORT" upload
grep -F 'com.google.android.gms:play-services-games-v2:' "$GB_EXPORT/graph.txt"
grep -F 'com.android.billingclient:billing:' "$GB_EXPORT/graph.txt"
grep -F 'com.google.android.gms:play-services-ads:' "$GB_EXPORT/graph.txt"
grep -F 'com.google.android.ump:user-messaging-platform:' "$GB_EXPORT/graph.txt"
if grep -F ' FAILED' "$GB_EXPORT/graph.txt"; then exit 1; fi
python3 -B Tools/GBA08/check_internal.py "$sdk" "$GB_EXPORT/launcher/build/outputs/bundle/release/launcher-release.aab"

#!/bin/bash
# Build only. No store upload, service activation or changes to the working Unity project.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
sdk="${1:?Existing isolated Play host}"
out="${2:?Fresh absolute output directory under Builds}"
[[ "$out" == "$PWD"/Builds/* && ! -e "$out" && "${GB_INTERNAL_PGS_ID:-}" =~ ^[1-9][0-9]{5,18}$ ]]
export GB_PRODUCTION_COMMERCE=1 GB_PRODUCTION_FREE=0 GB_PLAYER_PREVIEW=0 GB_COMMERCE_QA=0 GB_TEST_CHECKOUT=0
source Tools/PlayIntegration/StageAndroid.sh
stageAndroidHost
unset GB_QA05 GB_QA_TET GB_INTERNAL_TET GB_INTERNAL_RC
export GB_G09G_ART=1
python3 -B Tools/GBA08/artwork.py install "${4:?Verified GBA08 art directory}" "$host"
python3 -B Tools/GBA09/check_offer.py
python3 -B Tools/GBA09/festival.py "${5:?Approved Tết A+B art directory}" "$4" "$host"
cp Tools/GBA09/{TetPlay,SeasonReceipts}.cs "$host/Assets/"
mkdir -p "$lib/src/main/java/com/midflow/qa" "$host/Assets/Resources"
cp "$sdk/Assets/Plugins/Android/GooglePlayGamesManifest.androidlib/project.properties" "$lib/"
cp "$tools/Guest.gradle" "$lib/build.gradle"
cp "$tools"/{AdPolicy,PlayBridge,PlayCatalog,PlayWallet,PlayServices,PlayPublishing,ProductionCatalog,ProductionShop}.cs "$host/Assets/"
cp "$tools"/{GuestBuild,ReleaseExport}.cs "$host/Assets/Editor/"
cp "$sdk/Assets/Resources/BillingMode.json" "$host/Assets/Resources/"
cp "$sdk/Packages/"{manifest.json,packages-lock.json} "$host/Packages/"
grep -F '"com.unity.purchasing": "5.6.2"' "$host/Packages/manifest.json"
python3 -B "$tools/StageProduction.py" "${3:?Private config file}" "$host"
E="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1"
export JAVA_HOME="$E/PlaybackEngines/AndroidPlayer/OpenJDK" ANDROID_HOME="$HOME/Library/Android/sdk"
export GB_VARIANT=upload GB_EXPORT="$out/upload"
"$E/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath "$host" -buildTarget Android \
    -executeMethod ReleaseArt.Run -logFile "$out/export.log"
grep '^GB_RELEASE upload' "$out/export.log"
if grep -q 'Script attached to.*is missing' "$out/export.log"; then exit 1; fi
# Align the launcher label without changing the Unity save identity.
strings="$GB_EXPORT/launcher/src/main/res/values/strings.xml"
grep -q '<string name="app_name">Ghost Bubble Halloween Shooter</string>' "$strings"
sed -i '' 's|<string name="app_name">Ghost Bubble Halloween Shooter</string>|<string name="app_name">Ghost Bubble Adventure</string>|' "$strings"
python3 -B Tools/GBA09/store_icon.py "$GB_EXPORT"
python3 -B "$tools/FinishRelease.py" "$GB_EXPORT" upload
grep -F 'com.google.android.gms:play-services-games-v2:' "$GB_EXPORT/graph.txt"
grep -F 'com.android.billingclient:billing:' "$GB_EXPORT/graph.txt"
grep -F 'com.google.android.gms:play-services-ads:' "$GB_EXPORT/graph.txt"
grep -F 'com.google.android.ump:user-messaging-platform:' "$GB_EXPORT/graph.txt"
if grep -F ' FAILED' "$GB_EXPORT/graph.txt"; then exit 1; fi
python3 -B Tools/GBA08/audit_player.py "$GB_EXPORT/launcher/build/outputs/bundle/release/launcher-release.aab"
python3 -B Tools/GBA09/check_production.py "$GB_EXPORT/launcher/build/outputs/bundle/release/launcher-release.aab" "$3" "$JAVA_HOME/bin/java"

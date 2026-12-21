#!/bin/bash
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
out="$PWD/Builds/G04"
sdk=Builds/R03/fresh
host="$out/sdk"
tools=Tools/PlayIntegration
E="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1"
export JAVA_HOME="$E/PlaybackEngines/AndroidPlayer/OpenJDK" ANDROID_HOME="$HOME/Library/Android/sdk"
export GB_VARIANT=upload GB_EXPORT="$out/upload" GB_PLAYER_PREVIEW=0 GB_TEST_CHECKOUT=1 GB_COMMERCE_QA=1 GB_PRODUCTION_COMMERCE=0 GB_PRODUCTION_FREE=0
: "${GB_INTERNAL_PGS_ID:?Use private QA configuration}"
editor=("$E/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath "$host" -buildTarget Android)
df -h .
case "$1" in
stage)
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
    grep -F '"com.unity.purchasing": "5.6.2"' "$host/Packages/manifest.json"
 python3 -B Tools/GBA04/import_art.py "$2" "$host"
 ;;
check)
 python3 Tools/GBA04/prepare.py
 "${editor[@]}" -executeMethod IntegrationChecks.Run -campaignSeed 1729 -logFile "$out/tests.log"
 grep 'PLAY_HOST_CHECKS passed' "$out/tests.log"
 ;;
build)
 # Restore the pristine project settings before a repeat export. Keep the Library.
 [[ ! -e "$GB_EXPORT" ]]
 cp ProjectSettings/ProjectSettings.asset "$host/ProjectSettings/"
 if [[ -f "$host/Assets/Resources/PlayGamesSettings.asset" ]]; then
    backup=$(mktemp -d "$out/prior-sdk.XXXXXX")
    mv "$host/Assets/Resources/PlayGamesSettings.asset"{,.meta} "$backup/"
 fi
 python3 Tools/GBA04/prepare.py
 "${editor[@]}" -executeMethod VisualExport.Run -logFile "$out/export.log"
 grep '^GB_RELEASE upload' "$out/export.log"
 if grep -q 'Script attached to.*is missing' "$out/export.log"; then exit 1; fi
 sed -i '' 's|Ghost Bubble Halloween Shooter|Ghost Bubble Adventure|g' "$GB_EXPORT/launcher/src/main/res/values/strings.xml"
 python3 -B "$tools/FinishRelease.py" "$GB_EXPORT" upload
 if grep -F ' FAILED' "$GB_EXPORT/graph.txt"; then exit 1; fi
 unsigned="$GB_EXPORT/launcher/build/outputs/bundle/release/launcher-release.aab"
 bash "$tools/verify-internal.sh" "$unsigned" "$GB_INTERNAL_PGS_ID" 8 >"$out/verify.log" 2>&1
 "$JAVA_HOME/bin/java" -jar "$JAVA_HOME/../Tools/bundletool-all-1.17.2.jar" build-apks --bundle="$unsigned" --mode=universal --output="$out/game.apks" --overwrite
 unzip -p "$out/game.apks" universal.apk >"$out/GhostBubbleAdventure_QA.apk"
 ;;
esac

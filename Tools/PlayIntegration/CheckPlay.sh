#!/bin/bash
# Isolated compile and local checks only. Never attach SDKs to the offline QA APK.
set -euo pipefail
: "${UNITY_EDITOR:?Use Unity 6000.3.28f1}"
package=${1:?Official GooglePlayGamesPlugin-2.3.0.unitypackage}
test "$(shasum -a 256 "$package"|cut -d' ' -f1)" = 1b0ecc5e2fd5437e1c26863f63367f5c983452afc4eeae8a1e5dcaa07b9e7518
host=$(mktemp -d "$PWD/Builds/PlayCheck.XXXXXX")
echo "$host"
cp -R Assets Packages ProjectSettings docs "$host/"
mkdir -p "$host/Tools" "$host/Assets/Editor"
cp -R Tools/Campaign "$host/Tools/"
cp Tools/PlayIntegration/InstallPlay.cs "$host/Assets/Editor/"
python3 - "$host" <<'PY'
import json,sys
from pathlib import Path
p=Path(sys.argv[1])/'Packages/manifest.json'
data=json.loads(p.read_text())
data['dependencies']['com.unity.modules.unitywebrequesttexture']='1.0.0'
p.write_text(json.dumps(data,indent=2))
PY
editor=("$UNITY_EDITOR" -batchmode -nographics -projectPath "$host" -buildTarget Android)
"${editor[@]}" -executeMethod InstallPlay.Run -logFile "$host/install.log"
grep -q '"com.unity.purchasing": "5.6.2"' "$host/Packages/manifest.json"
"${editor[@]}" -quit -importPackage "$package" -logFile "$host/import.log"
cp Tools/PlayIntegration/{AdPolicy,PlayCatalog,PlayServices,PlayPublishing,PlayWallet,PlayBridge}.cs "$host/Assets/"
cp Tools/PlayIntegration/IntegrationChecks.cs "$host/Assets/Editor/"
"${editor[@]}" -quit -executeMethod IntegrationChecks.Run -campaignSeed 1729 -logFile "$host/local.log"
grep '^PROGRAM_CHECKS passed' "$host/local.log"
test -s "$host/Library/ScriptAssemblies/Google.Play.Games.dll"
grep -E '^(REPORT_CHECKS|ORDER_CHECKS|PROFILE_IO)' "$host/local.log"
grep '^PLAY_HOST_CHECKS passed' "$host/local.log"
if [[ "${2:-}" == "--guest-apk" ]]; then
    lib="$host/Assets/Plugins/Android/GooglePlayGamesManifest.androidlib"
    test ! -e "$lib/AndroidManifest.xml"
    cp Tools/PlayIntegration/GuestManifest.xml "$lib/AndroidManifest.xml"
    mkdir -p "$lib/src/main/java/com/midflow/qa"
    cp Tools/PlayIntegration/GuestAds.java "$lib/src/main/java/com/midflow/qa/"
    cp Tools/PlayIntegration/Guest.gradle "$lib/build.gradle"
    cp Tools/PlayIntegration/GuestBuild.cs "$host/Assets/Editor/"
    "$UNITY_EDITOR" -batchmode -quit -projectPath "$host" -buildTarget Android \
        -executeMethod CampaignAndroidBuild.BuildQaApk -campaignApkOutput "$host/guest.apk" -logFile "$host/game.log"
    grep '^CAMPAIGN_APK succeeded' "$host/game.log"
    shasum -a 256 "$host/guest.apk"
fi

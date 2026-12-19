#!/bin/bash
# Run from the project root. Use a verified, current integration host and a NEW output directory.
set -euo pipefail
host=${1:?Guest host prepared by CheckPlay.sh --guest-apk}
out=${2:?new folder under Builds}
test ! -e "$out"
test -e "$host/Assets/Editor/GuestBuild.cs"
diff -qr Assets/SweetHalloween/Scripts "$host/Assets/SweetHalloween/Scripts"
mkdir "$out"
out=$(cd "$out" && pwd)
python3 -B Tools/MemoryLab/Stage.py "$host" "$out"
build() {
    local project=$1 name=$2 method=$3
    shift 3
    "$UNITY_EDITOR" -batchmode -quit -projectPath "$out/$project" -buildTarget Android \
        -executeMethod "$method" -campaignApkOutput "$out/$name.apk" -logFile "$out/$name.log" "$@"
    test -s "$out/$name.apk"
    grep 'CAMPAIGN_APK succeeded' "$out/$name.log"
}
build dev dev CampaignAndroidBuild.BuildQaApk
build rel rel CampaignAndroidBuild.BuildQaApk -localReleaseQA
cp Tools/MemoryLab/Backend.cs "$out/rel/Assets/SweetHalloween/Editor/"
build rel alt Backend.Compare -localReleaseQA

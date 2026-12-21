#!/usr/bin/env bash
# Execute from a clean checkout with a licensed Android-capable Editor.
set -euo pipefail
cd "$(dirname "$0")/.."
: "${UNITY_EDITOR:?Set UNITY_EDITOR to the 6000.3.28f1 executable}"
out="$PWD/Builds/$(date +%Y%m%d-%H%M%S)-$$"
mkdir -p "$out" Logs
echo "Evidence in $out"
git rev-parse HEAD > "$out/source.txt"
git status --short >> "$out/source.txt"
run_gate() {
    local label=$1 result=0
    shift
    "$@" > "$out/$label.stdout" 2>&1 || result=$?
    echo "$result" > "$out/$label.exit"
    echo "$label exit $result"
    return "$result"
}
run_gate source git diff --check HEAD
run_gate assets python3 Tools/AssetInventory.py
run_gate manifest git diff --exit-code HEAD -- docs/assets.csv
run_gate packages python3 -c 'import json
dependencies=json.load(open("Packages/manifest.json"))["dependencies"]
locked=json.load(open("Packages/packages-lock.json"))["dependencies"]
for name,version in dependencies.items():
    if locked[name]["version"] != version: raise ValueError(name)'
editor=("$UNITY_EDITOR" -batchmode -projectPath "$PWD" -buildTarget Android)
run_gate edit "${editor[@]}" -quit -nographics -executeMethod ProgramChecks.Run -campaignSeed 1729 -logFile "$out/edit.log"
grep -F 'CORE_CHECKS passed' "$out/edit.log"
grep -F 'PROGRAM_CHECKS passed' "$out/edit.log"
cp Builds/CampaignAudit/summary.txt "$out/solver.txt"
run_gate play "${editor[@]}" -executeMethod CampaignSmokeCheck.Run -campaignSeed 1729 -captureFullscreenLayout -logFile "$out/play.log"
grep -F 'CAMPAIGN_SMOKE result=0' "$out/play.log"
cp Logs/responsive-*.png "$out/"
run_gate campaign "${PWSH:-pwsh}" -NoProfile -File Tools/Validate-Campaign.ps1
run_gate android "${editor[@]}" -quit -executeMethod CampaignAndroidBuild.BuildQaApk -campaignApkOutput "$out/qa.apk" -logFile "$out/android.log"
grep -F 'CAMPAIGN_APK succeeded' "$out/android.log"
shasum -a 256 "$out/qa.apk" | tee "$out/sha256.txt"
build_tools="${ANDROID_BUILD_TOOLS:-${ANDROID_HOME:-$HOME/Library/Android/sdk}/build-tools/36.0.0}"
run_gate apk_audit python3 Tools/AuditAndroid.py "$out/qa.apk" "$build_tools"

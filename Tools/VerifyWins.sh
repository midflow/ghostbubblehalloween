#!/usr/bin/env bash
# Re-execute the approved inputs without invoking the planner.
set -euo pipefail
cd "$(dirname "$0")/.."
: "${UNITY_EDITOR:?Set UNITY_EDITOR to the Unity 6000.3.28f1 executable}"
mkdir -p Builds/Program
out="$PWD/Builds/Program/wins"
result=0
"$UNITY_EDITOR" -batchmode -projectPath "$PWD" -buildTarget Android \
    -executeMethod CampaignSmokeCheck.Run -campaignSeed 1729 -verifyWins \
    -logFile "$out.log" > "$out.stdout" 2>&1 || result=$?
echo "$result" > "$out.exit"
grep '^WIN_RUN ' "$out.log" || true
if ((result)); then exit "$result"; fi
python3 -B Tools/CheckWins.py "$out.log"

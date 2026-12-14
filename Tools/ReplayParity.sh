#!/usr/bin/env bash
# Run in a dedicated Unity checkout. Never derive verifier expectations from its own events.
set -euo pipefail
cd "$(dirname "$0")/.."
: "${UNITY_EDITOR:?Set UNITY_EDITOR to Unity 6000.3.28f1}"
mkdir -p Builds/Program
# A separate verifier never silently reuses a prior forecast or an incomplete run.
for id in 032 038 048 053 033 037 041; do
    path="$id-effective-1729.csv"
    test -s "Tools/Campaign/ReplayInputs/$path"
    test -s "Tools/Campaign/PhysicsBaseline/$path"
done
run_replay() {
    local label=$1 flag=$2 result=0
    local target="$PWD/Builds/Program/$label"
    "$UNITY_EDITOR" -batchmode -projectPath "$PWD" -buildTarget Android -executeMethod CampaignSmokeCheck.Run \
        -campaignSeed 1729 -compareTrace "$flag" -logFile "$target.log" > "$target.stdout" 2>&1 || result=$?
    echo "$result" > "$target.exit"
    grep 'UNITY_PARITY ' "$target.log" || true
    echo "$label exit $result"
    return "$result"
}
run_replay forecast -physicsReplay
run_replay verify -verifyForecast
python3 Tools/CheckPhysicsReplay.py Builds/Program/forecast.log Builds/Program/verify.log
python3 -B Tools/TestPhysicsReplay.py

#!/usr/bin/env bash
# Pinned probes, fresh search and independent replay each run in separate Editors.
set -euo pipefail
cd "$(dirname "$0")/.."
: "${UNITY_EDITOR:?Set UNITY_EDITOR to Unity 6000.3.28f1}"
out=${1:?Fresh directory under Builds}
# Run-QA prints an absolute path. Keep relative paths rooted at the project too.
if [[ "$out" != /* ]]; then out="$PWD/$out"; fi
mkdir "$out"
run_contact() {
    local log="$out/$1" result=0
    shift
    "$UNITY_EDITOR" -batchmode -projectPath "$PWD" -buildTarget Android \
        -executeMethod CampaignSmokeCheck.Run -campaignSeed 1729 "$@" \
        -logFile "$log.log" > "$log.stdout" 2>&1 || result=$?
    echo "$result" > "$log.exit"
    echo "$log exit $result"
    return "$result"
}
run_contact pinned -verifyWins -auditContacts
python3 -B Tools/CheckContacts.py --pinned "$out/pinned.log"
python3 -B Tools/TestContacts.py "$out/pinned.log"
run_contact search -seekWins -auditContacts -searchAttempts 3
run_contact playback -verifyWins -auditContacts -winFolder Builds/WinSearch/60x2
python3 -B Tools/CheckContacts.py "$out/search.log" "$out/playback.log"

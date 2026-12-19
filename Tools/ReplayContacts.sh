#!/usr/bin/env bash
# After ContactMatrix.sh, replay each winner without invoking the search heuristic.
set -euo pipefail
cd "$(dirname "$0")/.."
: "${UNITY_EDITOR:?Set UNITY_EDITOR to Unity 6000.3.28f1}"
out=${1:?Contact matrix directory}
# Run-QA prints an absolute path. Keep relative paths rooted at the project too.
if [[ "$out" != /* ]]; then out="$PWD/$out"; fi
python3 -B Tools/CheckContacts.py "$out"
mkdir "$out/playback"
for seed in 1729 42 2026; do
    for fps in 30 60 120; do
        path="$out/playback/s${seed}f${fps}"
        result=0
        "$UNITY_EDITOR" -batchmode -projectPath "$PWD" -buildTarget Android \
            -executeMethod CampaignSmokeCheck.Run -verifyWins -auditContacts \
            -campaignSeed "$seed" -contactFps "$fps" -winLevels 41,32 \
            -winFolder "Builds/WinSearch/${fps}x1" -logFile "$path.log" > "$path.stdout" 2>&1 || result=$?
        echo "$result" > "$path.exit"
        echo "seed $seed fps $fps replay exit $result"
        if ((result)); then exit "$result"; fi
    done
done
python3 -B Tools/CheckContacts.py --replay "$out"

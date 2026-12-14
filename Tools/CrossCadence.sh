#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
: "${UNITY_EDITOR:?Set UNITY_EDITOR to Unity 6000.3.28f1}"
out=${1:?New output directory under Builds}
# Run-QA prints an absolute path. Keep relative paths rooted at the project too.
if [[ "$out" != /* ]]; then out="$PWD/$out"; fi
mkdir "$out"
git rev-parse HEAD > "$out/source.txt"
shasum -a 256 Tools/Campaign/CadenceInputs/*.csv > "$out/inputs.sha256"
failed=0
for seed in 1729 42 2026; do
    for fps in 30 60 120; do
        path="$out/s${seed}f${fps}"
        status=0
        "$UNITY_EDITOR" -batchmode -projectPath "$PWD" -buildTarget Android \
            -executeMethod CampaignSmokeCheck.Run -verifyWins -auditContacts \
            -campaignSeed "$seed" -contactFps "$fps" -winLevels 41,32 \
            -winFolder Tools/Campaign/CadenceInputs -logFile "$path.log" > "$path.stdout" 2>&1 || status=$?
        echo "$status" > "$path.exit"
        echo "$seed $fps exit $status"
        grep -E '^WIN_RUN |^CONTACT_DRIFT |^InvalidDataException:' "$path.log" || true
        if ((status)); then failed=1; fi
        if ((status>1)); then exit "$status"; fi
    done
done
shasum -a 256 -c "$out/inputs.sha256"
python3 -B Tools/TestCadence.py "$out"
exit "$failed"

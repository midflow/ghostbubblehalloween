#!/usr/bin/env bash
# Dedicated Editor. Never run concurrently with another Unity batch in this checkout.
set -euo pipefail
cd "$(dirname "$0")/.."
: "${UNITY_EDITOR:?Set UNITY_EDITOR to the 6000.3.28f1 executable}"
out=${1:?Fresh directory under Builds}
# Run-QA prints an absolute path. Keep relative paths rooted at the project too.
if [[ "$out" != /* ]]; then out="$PWD/$out"; fi
mkdir "$out"
git rev-parse HEAD > "$out/source.txt"
git diff HEAD -- Assets Packages ProjectSettings | shasum -a 256 >> "$out/source.txt"
failed=0
for seed in 1729 42 2026; do
    for fps in 30 60 120; do
        label="$out/s${seed}f${fps}"
        status=0
        "$UNITY_EDITOR" -batchmode -projectPath "$PWD" -buildTarget Android \
            -executeMethod CampaignSmokeCheck.Run -seekWins -auditContacts -searchAttempts 3 \
            -campaignSeed "$seed" -contactFps "$fps" -winLevels 41,32 \
            -logFile "$label.log" > "$label.stdout" 2>&1 || status=$?
        echo "$status" > "$label.exit"
        echo "seed $seed fps $fps exit $status"
        grep -E '^WIN_RUN |^CONTACT_DRIFT ' "$label.log" || true
        if ((status)); then failed=1; fi
        if ((status > 1)); then exit "$status"; fi
    done
done
python3 -B Tools/CheckContacts.py "$out"
exit "$failed"

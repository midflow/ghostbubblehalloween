#!/bin/bash
set -euo pipefail
base=${1#"$PWD"/}
test "$(git rev-parse HEAD)" = "$(cat "$base/source.txt")"
mkdir "$base/contacts"
bash Tools/VerifyContacts.sh "$base/contacts/regression"
bash Tools/VerifyWins.sh
bash Tools/ReplayParity.sh
out="$PWD/Builds/Program/casts08"
result=0
"$UNITY_EDITOR" -batchmode -projectPath "$PWD" -buildTarget Android -executeMethod CampaignSmokeCheck.Run -logFile "$out.log" -campaignSeed 1729 -castMatrix > "$out.stdout" 2>&1 || result=$?
echo "$result" > "$out.exit"
python3 -B Tools/CheckCasts.py "$out.log"
bash Tools/ContactMatrix.sh "$base/contacts/matrix"
bash Tools/ReplayContacts.sh "$base/contacts/matrix"

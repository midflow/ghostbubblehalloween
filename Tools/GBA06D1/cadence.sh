#!/bin/bash
# Use the existing Unity gates against the 150-stage disposable Android host.
set -euo pipefail
host="${1:?isolated host}"
target="${2:?fresh evidence directory}"
test "$host" != "$PWD"
test -d "$host/Assets/SweetHalloween"
test -d "$host/Tools/Campaign/CadenceInputs"
mkdir "$target"
for d in CadenceInputs UnityWins;do
 for input in Tools/Campaign/"$d"/*.csv;do cmp "$input" "$host/$input";done
done
run_case(){
 local name="$1" code=0
 shift
 "$UNITY_EDITOR" -batchmode -projectPath "$host" -buildTarget Android -executeMethod CampaignSmokeCheck.Run -verifyWins "$@" -logFile "$target/$name.log" > "$target/$name.stdout" 2>&1 || code=$?
 echo "$code" >"$target/$name.exit"
 echo "$name exit $code"
 if ((code));then grep -E 'Exception:|CONTACT_DRIFT|WIN_RUN |error CS' "$target/$name.log"|tail -4;return "$code";fi
}
for seed in 1729 42 2026;do
 args=(-auditContacts -campaignSeed "$seed" -winLevels 41,32 -winFolder Tools/Campaign/CadenceInputs)
 run_case "jitter-$seed" "${args[@]}" -contactFps 60 -variableCadence
done
python3 -B Tools/VariableCadence.py "$target" --verify
for seed in 1729 42 2026;do
 for fps in 30 60 120;do
  run_case "s${seed}f$fps" -auditContacts -campaignSeed "$seed" -winLevels 41,32 -winFolder Tools/Campaign/CadenceInputs -contactFps "$fps"
 done
done
python3 -B Tools/CheckCadence.py "$target"
python3 -B Tools/TestCadence.py "$target"
run_case wins -campaignSeed 1729 -winLevels 33,41,32,38,48,53,37 -winFolder Tools/Campaign/UnityWins

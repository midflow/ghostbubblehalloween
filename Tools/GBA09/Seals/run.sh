#!/bin/bash
# Always stage the C# rules and Editor from the same revision.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
tools=Tools/GBA09/Seals
dir="${1:?new absolute directory under Builds/G09}"
[[ "$dir" == "$PWD"/Builds/G09/* && ! -e "$dir" && "$dir" != *..* ]]
[[ "$(df -k . | tail -1 | awk '{print $4}')" -gt 31457280 ]]
editor="${UNITY_EDITOR:?Unity 6000.3.28f1}"
mono="$(dirname "$editor")/../Resources/Scripting/MonoBleedingEdge/bin"
mkdir -p "$dir/host/Logs"
cp -R Assets Packages ProjectSettings "$dir/host/"
"$mono/mcs" -out:"$dir/solver.exe" Assets/SweetHalloween/Scripts/Specials/SealPuzzle.cs "$tools"/*.cs
"$mono/mono" "$dir/solver.exe" test
"$mono/mono" "$dir/solver.exe" Assets/SweetHalloween/Resources/TetSeals.txt "$dir" > "$dir/search.log"
exitcode=0
SEAL_PROOF="$dir" "$editor" -batchmode -nographics -projectPath "$dir/host" -buildTarget Android \
  -executeMethod SealParity.Run -logFile "$dir/unity.log" >"$dir/unity.stdout" 2>&1 || exitcode=$?
echo "$exitcode" > "$dir/unity.exit"
grep '^SEAL stage=' "$dir/unity.log" || true
if [[ $exitcode != 0 ]]; then exit "$exitcode"; fi
python3 -B "$tools/certify.py" "$dir" "$dir/solver.exe" "$mono/mono"

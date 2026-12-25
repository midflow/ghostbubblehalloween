#!/bin/bash
# Isolated host only. The inputs are the private F2/G contacts exports.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
out=${1:?new absolute path under Builds/G09}
[[ "$out" == "$PWD"/Builds/G09/* && ! -e "$out" && "$out" != *..* ]]
[[ $(df -k .|tail -1|awk '{print $4}') -gt 31457280 ]]
mkdir -p "$out/host"
cp -R Assets Packages ProjectSettings "$out/host/"
cp Tools/GBA09/SealUpgradeChecks.cs "$out/host/Assets/SweetHalloween/Editor/"
cp "${2:?F2 contacts.csv}" "$out/F2.csv"
cp "${3:?G contacts.csv}" "$out/G.csv"
code=0
G09_UPGRADE="$out" "${UNITY_EDITOR:?6000.3.28f1}" -batchmode -nographics -projectPath "$out/host" \
    -buildTarget Android -executeMethod SealUpgradeChecks.Run -logFile "$out/log" >"$out/out" 2>&1 || code=$?
echo "$code" >"$out/exit"
[[ $code == 0 && $(grep -c '^G09_UPGRADE .*restore=ok' "$out/log") == 18 ]]
grep '^G09_UPGRADE complete' "$out/log"

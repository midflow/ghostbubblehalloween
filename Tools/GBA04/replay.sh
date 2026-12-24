#!/bin/bash
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
export UNITY_EDITOR="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity"
host="$PWD/Builds/G04/sdk"
cp Tools/{VerifyWins,ReplayParity,CrossCadence}.sh Tools/*.py "$host/Tools/"
cd "$host"
bash Tools/VerifyWins.sh
bash Tools/ReplayParity.sh
python3 -B Tools/VariableCadence.py Builds/variable
bash Tools/CrossCadence.sh Builds/cadence

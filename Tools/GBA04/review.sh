#!/bin/bash
set -eu
cd "$(git rev-parse --show-toplevel)"
out="$PWD/Builds/G04/follow"
mkdir -p "$out"
python3 Tools/GBA04/prepare.py
rc=0
"$HOME/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity" -batchmode -projectPath "$PWD/Builds/G04/sdk" -buildTarget Android -executeMethod CampaignSmokeCheck.Run -campaignSeed 1729 -artReview -logFile "$out/review.log" || rc=$?
echo "$rc" >"$out/review.exit"
exit "$rc"

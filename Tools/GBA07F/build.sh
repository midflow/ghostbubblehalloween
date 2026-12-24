#!/bin/bash
set -euo pipefail
export G07F_SOURCE="$(cd "$1" && pwd)"
test -f "$G07F_SOURCE/THEME_ASSET_MANIFEST.json"
# Disposable clean Guest checkout, never run on the release workspace.
test -d Builds/G04/sdk
sed 's|spells.py "$G07B_SOURCE";|spells.py "$G07B_SOURCE"; python3 -B Tools/GBA07F/stage_f.py "$G07F_SOURCE";|' Tools/GBA06D2/guest.sh > Tools/GBA07F/export.local.sh
grep -q stage_f Tools/GBA07F/export.local.sh
bash Tools/GBA07F/export.local.sh "$HOME/Downloads/GhostBubbleAdventure_GBA06C_ProductionArt_v1.zip" "$2" "$HOME/Downloads/GBA07A_Codex_Input.zip" "$HOME/Downloads/GBA07A_Special_Review.zip"

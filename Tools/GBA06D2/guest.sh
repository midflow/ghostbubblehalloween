#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
export D1_SOURCE="${1:?approved 06C zip}"
name="${2:?unique build name}"
[[ "$name" =~ ^d2[a-z0-9]+$ ]]
host=Builds/G04/sdk
export G07B_SOURCE="${4:-}"
if [[ -n "$G07B_SOURCE" ]]; then
    test -n "${3:-}"
    test ! -e "$host/Assets/OriginalSpells.cs"
    test ! -e "$host/Assets/OriginalSpells.cs.meta"
fi
export G07_SOURCE="${3:-}"
if [[ -n "$G07_SOURCE" ]]; then
    test ! -e "$host/Assets/OriginalFaces.cs"
    test ! -e "$host/Assets/OriginalFaces.cs.meta"
fi
test ! -e "Builds/G06/$name"
test ! -e "$host/Assets/SweetHalloween/Resources/Seasons.meta"
test ! -f "$host/Assets/Resources/PlayGamesSettings.asset"
cp Tools/GBA06D2/SeasonChecks.cs "$host/Assets/Editor/"
test ! -e "$host/Assets/SweetHalloween/Resources/Seasons"
mkdir -p Builds/G06
sed '/^cp Tools\/GBA05\/QaGuide.cs/a\
python3 -B Tools/GBA06D1/qa.py "$D1_SOURCE"\
if [[ -n "$G07_SOURCE" ]]; then python3 -B Tools/GBA07A/stage.py "$G07_SOURCE"; fi\
if [[ -n "$G07B_SOURCE" ]]; then python3 -B Tools/GBA07B/spells.py "$G07B_SOURCE"; fi
' Tools/GBA05/qa.sh > Builds/G06/export.tmp
sed 's|Tools/GBA05/qa.sh|Builds/G06/export.tmp|g' Tools/GBA06/build.sh > Builds/G06/one.tmp
# A Resources directory would otherwise be packaged by a subsequent unrelated export.
stash="Builds/G06/$name/fixture"
restore_host() {
    local d="$host/Assets/SweetHalloween/Resources/Seasons"
    if [[ -d "$d" && ! -L "$d" && ! -e "$stash" ]]; then
        mv "$d" "$stash"
        if [[ -f "$d.meta" ]]; then mv "$d.meta" "$stash.meta"; fi
    fi
    if [[ -n "$G07_SOURCE" ]]; then
        cp Tools/GBA06D2/SeasonChecks.cs "$host/Assets/Editor/"
        for f in "$host"/Assets/Original{Faces,Spells}.cs{,.meta}; do
            if [[ "$f" == *OriginalSpells* && -z "$G07B_SOURCE" ]]; then continue; fi
            if [[ -f "$f" ]]; then mv "$f" "Builds/G06/$name/"; fi
        done
    fi
    cp Tools/GBA05/QaGuide.cs "$host/Assets/"
    cp Tools/GBA06/CupProbe.cs "$host/Assets/"
    python3 Tools/GBA04/prepare.py
}
trap restore_host EXIT
bash Builds/G06/one.tmp "$name"

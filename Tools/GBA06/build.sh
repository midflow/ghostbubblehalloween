#!/bin/bash
# Use Tools/GBA05/stage.sh first. Do not alter the release profile.
set -euo pipefail
cd "$(dirname "$0")/../.."
host="$PWD/Builds/G04/sdk"
d="$PWD/Builds/G06/${1:-guest}"
test ! -e "$d"
test -d "$host/Assets/SweetHalloween" && test ! -L "$host"
[[ "$d" =~ /Builds/G06/[a-zA-Z0-9]+$ ]]
mkdir -p "$d"
cp Tools/GBA06/CupProbe.cs "$host/Assets/"
# The GBA-05 exporter refreshes scripts and the isolated 150-level catalog.
sed -e 's|^d=.*|d="$GB06_OUT"|' -e '/^python3 Tools\/GBA04\/prepare.py/a\
python3 Tools/GBA06/instrument.py
' Tools/GBA05/qa.sh > "$d/export.sh"
export GB06_OUT="$d"
# Resolve the original repository working directory instead of the export folder.
sed -e 's|^cd .*|cd "$GB06_ROOT"|' "$d/export.sh" > "$d/run.sh"
export GB06_ROOT="$PWD"
bash "$d/run.sh"

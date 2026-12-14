#!/usr/bin/env bash
# Run after TestDeviceSession on the isolated offline QA emulator.
set -euo pipefail
source "$(dirname "$0")/GBQADevice.sh"
out=${1:?new directory}
mkdir "$out"
pkg=com.midflow.ghostbubblehalloween
trap 'device shell wm size reset' EXIT
device shell wm size 720x1280
launch() {
    device shell am force-stop "$pkg"
    device shell am start -W -n "$pkg/com.unity3d.player.UnityPlayerActivity" >/dev/null
    sleep 7
    pid=$(device shell pidof "$pkg" | tr -d '\r')
}
tap() {
    device shell input tap "$1" "$2"
    sleep "${3:-1}"
}
capture() { device exec-out screencap -p > "$out/$1.png"; }
events() {
    device logcat -d --pid="$pid" > "$out/$1.log"
    if grep -E 'E Unity|FATAL EXCEPTION|ANR in ' "$out/$1.log"; then exit 1; fi
    sed -n 's/.*Unity *: \(GB_.*\)/\1/p' "$out/$1.log" > "$out/$1.txt"
    test -s "$out/$1.txt"
}
# The previous campaign capture entered Orbit. Resume it without spending a life.
launch
tap 205 989 5
capture orbit-brief
tap 360 910
device shell input swipe 360 830 430 300 360
sleep 4
tap 654 157
capture orbit-progress
events orbit
grep -F 'SHOT level=2 ' "$out/orbit.log" | grep -F 'left=24 result=Ready'
grep -F 'GB_BRIEF mode=None level=2 opening=False shots=24' "$out/orbit.txt"
launch
tap 512 1142
capture album
tap 495 496
capture locked
tap 360 967
tap 222 496
capture companion
tap 360 837
capture selection
tap 360 986
tap 205 1142
for y in 401 503 605 706; do tap 360 "$y"; done
capture muted
events toggles
off='GB_OPTIONS music=False sound=False haptic=0 reduced=True vi=False'
grep -F "$off" "$out/toggles.txt"
launch
events cold
grep -F "$off" "$out/cold.txt"
tap 205 1142
capture persisted
for y in 401 503 605 706; do tap 360 "$y"; done
tap 360 910
tap 360 830 3
tap 178 324 5
tap 360 910
device shell input swipe 360 830 350 300 360
sleep 4
device shell input keyevent 4
sleep 1
capture back
tap 360 471
capture paused-settings
tap 360 910
tap 360 600 4
capture home
events home
grep -F 'GB_OPTIONS music=True sound=True haptic=1 reduced=False vi=False' "$out/home.txt"
grep -F 'GB_HOME level=1 sequence=1 left=24' "$out/home.txt"
launch
tap 205 989 5
capture restored
tap 360 910
device shell input swipe 360 830 430 300 360
sleep 4
capture continued
events resume
grep -F 'GB_BRIEF mode=None level=1 opening=True shots=24' "$out/resume.txt"
python3 - "$out" <<'PY'
from pathlib import Path
import sys,re
def shot(name):
    text=(Path(sys.argv[1])/(name+'.log')).read_text(errors='replace')
    rows=re.findall(r'SHOT level=1 seed=(-?\d+) seq=(\d+) .*?before=(\w+) after=(\w+) left=(\d+)',text)
    if len(rows)!=1: raise ValueError(name)
    return rows[0]
a,b=shot('home'),shot('resume')
if a[0]!=b[0] or a[3]!=b[2] or (a[1],b[1],b[4])!=('1','2','23'):
    raise ValueError((a,b))
print("Cold resume retained seed, board, turn and budget",a,b)
PY

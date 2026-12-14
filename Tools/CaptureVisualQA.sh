#!/usr/bin/env bash
# For an isolated GBQA emulator only. Plays level 1 using real touches and uses a life.
set -euo pipefail
: "${ANDROID_HOME:?Set Android SDK path}"
out=${1:?Supply a fresh output directory}
height=${2:?Use 1280 or 1600}
adb="$ANDROID_HOME/platform-tools/adb"
device() {
    # Unity can restart ADB during batch shutdown. Wait for the isolated target
    # before issuing input. Never retry a gesture that might have been delivered.
    local attempt
    for attempt in {1..12}; do
        if [[ "$("$adb" -s emulator-5582 get-state)" == device ]]; then
            "$adb" -s emulator-5582 "$@"
            return
        fi
        sleep 1
    done
    echo "GBQA did not reconnect" >&2
    return 1
}
[[ "$(device shell getprop ro.boot.qemu.avd_name | tr -d '\r')" == GBQA ]] || exit 2
[[ "$height" == 1280 || "$height" == 1600 ]] || exit 2
mkdir "$out"
pkg=com.midflow.ghostbubblehalloween
shot() {
    device exec-out screencap -p > "$out/$1.png"
    python3 - "$out/$1.png" "$height" <<'PY'
import struct,sys
with open(sys.argv[1],"rb") as f:
    header=f.read(24)
if header[:8] != b'\x89PNG\r\n\x1a\n' or struct.unpack('>II',header[16:24]) != (720,int(sys.argv[2])):
    raise SystemExit("Invalid screenshot")
PY
}
device shell am force-stop "$pkg"
device shell wm size "720x$height"
trap 'device shell wm size reset' EXIT
device shell am start -W -n "$pkg/com.unity3d.player.UnityPlayerActivity" > "$out/launch.txt"
sleep 8
pid=$(device shell pidof "$pkg" | tr -d '\r')
if [[ "${3:-}" == switch ]]; then
    device shell input tap 205 "$((height*893/1000))"
    sleep 1
    device shell input tap 360 "$((height/2+166))"
    sleep 1
    shot settings
    device shell input tap 360 "$((height/2+270))"
    sleep 1
fi
shot menu
device shell input tap 360 "$((height*648/1000))"
sleep 3
shot chapter
device shell input tap 178 "$((height*253/1000))"
sleep 5
shot hud
device shell input tap 654 61
sleep 2
shot pause
device shell input tap 360 "$((height/2+268))"
sleep 1
for x in 350 430 346; do
    if [[ "$x" == 346 ]]; then
        device shell input tap 338 "$((height-68))"
        device shell input tap 508 "$((height-68))"
        sleep 1
        shot armed
    fi
    device shell input swipe 360 "$((height-450))" "$x" 300 360
    sleep 3
    shot "shot-$x"
done
sleep 13
shot victory
device shell dumpsys meminfo "$pkg" > "$out/memory.txt"
if [[ "${4:-}" == orbit ]]; then
    device shell input tap 360 "$((height/2+378))"
    sleep 5
    shot orbit
fi
device logcat -d --pid="$pid" > "$out/device.log"
grep 'SHOT level=1' "$out/device.log"
grep -q 'SHOT level=1 .*result=Win' "$out/device.log"
grep -q "SHOT level=1 .*result=Win cast=Pumpkin+Rainbow" "$out/device.log"
grep -q "VILLAGE_VICTORY level=1 " "$out/device.log"
[[ "$(grep -c "VILLAGE_VICTORY level=1 " "$out/device.log")" == 1 ]]
[[ "$(grep -c "SHOT level=1 " "$out/device.log")" == 3 ]]
if grep -E 'E Unity|FATAL EXCEPTION|ANR in ' "$out/device.log"; then exit 1; fi
echo "Level 1 win logged. Inspect captures before visual acceptance."

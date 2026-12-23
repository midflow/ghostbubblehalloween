#!/bin/bash
# Only on a newly created, disposable read-only emulator. Never point this at a phone.
set -euo pipefail
export ANDROID_SERIAL=emulator-5586
app=com.midflow.ghostbubble.qa
activity="$app/com.unity3d.player.UnityPlayerActivity"
[[ "${1:-}" == --disposable-guest && "$(adb shell getprop ro.kernel.qemu)" == 1 ]]
[[ "$(adb shell getconf PAGE_SIZE)" == 16384 ]]
out=${2:?new output folder required}
mkdir "$out"
focus(){ adb shell dumpsys window | grep mCurrentFocus | grep -Fq "$activity"; }
launch(){
    adb shell am force-stop "$app"
    adb shell am start -W -n "$activity" "$@" >/dev/null
    pid=$(adb shell pidof "$app")
    [[ "$pid" =~ ^[0-9]+$ ]]
}
trace(){ adb logcat -d -v raw --pid="$pid" -s Unity | grep -E '^(PAIR_|G07|D1_AMMO|GB06_|.*Exception:|.*Error:)' > "$out/$key.log" || true; }
tap(){ focus; adb shell input tap "$@"; sleep 1; }
snap(){ focus; adb exec-out screencap -p >"$out/$key-$1.png"; }
adb shell wm size 720x1280
shift 2
n=0
for pair in "$@"; do
    [[ "$pair" =~ ^[1-6][1-6]$ && "${pair:0:1}" -le "${pair:1:1}" ]]
    if (( n % 5 == 0 ));then
        key=init$pair
        adb shell am force-stop "$app"
        adb shell pm clear "$app" |grep Success
        launch
        sleep 6
        tap 170 150
        tap 360 780
        sleep 1
        trace
        grep -q 'GB06_APPLY christmas' "$out/$key.log"
        # Settings before first map, then cold-start directly into the level.
        tap 180 1140
        tap 360 840
        snap language
    fi
    key=$pair
    launch --ez artReplay true --ei qaStage 7 --ei qaSeed 1729 --ei qaPair "$pair"
    for i in {1..24};do
        sleep .55
        trace
        if grep -q "^PAIR_READY $pair " "$out/$key.log";then break;fi
    done
    sleep .45
    snap ready
    grep -q "^PAIR_READY $pair " "$out/$key.log"
    focus
    adb shell input swipe 360 881 185 400 245
    sleep 2
    trace
    snap result
    grep "^PAIR_DONE $pair " "$out/$key.log"
    n=$((n+1))
done

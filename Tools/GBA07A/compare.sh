#!/bin/bash
# Only on a new non-persistent 16K AVD. No USB device resets or resizes.
set -euo pipefail
export ANDROID_SERIAL=emulator-5586
g=com.midflow.ghostbubble.qa
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
dir=/sdcard/Android/data/$g/files
focus(){ adb shell dumpsys window | grep mCurrentFocus | grep -Fq "$g/"; }
trace(){ adb logcat -d -v raw --pid="$pid" -s Unity |grep -E '^(GB06_|D1_|G07 |.*Exception:|.*Error:)' > "$key.log" || true; }
launch(){
    key=$1
    shift
    adb shell am force-stop "$g"
    adb shell am start -W -n "$g/com.unity3d.player.UnityPlayerActivity" --ez artReplay true --ei qaSeed 1729 "$@" >/dev/null
    sleep 1
    pid=$(adb shell pidof "$g")
    test -n "$pid"
    for i in {1..36};do
        trace
        if grep -q "^$expected" "$key.log";then break;fi
        sleep .4
    done
    grep "^$expected" "$key.log"
    focus
    adb exec-out cat "$dir/anchors.json" >"$key.json"
}
pair(){
    expected='G07 pair'
    launch "$1" --ei qaStage "$2" --ez gba07 true --ez gba07Pair true
    for face in A B; do adb exec-out cat "$dir/g07$face.png" >"${key}_$face.png";done
}
if [[ "$1" == pair ]];then pair "$2" "$3";exit;fi
if [[ "$1" == matrix ]];then
    for size in 720x1280 1080x2400 960x1280; do
        adb shell wm size "$size"
        pair "$size" 7
    done
    adb shell wm size 720x1280
    pair palette 48
    exit
fi
test "$1" = replay
adb shell wm size 720x1280
for enabled in false true;do
    adb shell pm clear "$g" |grep Success
    expected='GB06_BOARD original 1729'
    launch "replay_$enabled" --ei qaStage 7 --ez gba07 "$enabled"
    adb exec-out screencap -p >"$key.png"
    for x in 185 451 310 565;do
        focus
        adb shell input swipe 360 881 "$x" 400 245
        sleep 1.65
    done
    trace
    grep '^GB06_SHOT 4 ' "$key.log"
    grep -E '^(D1_AMMO|GB06_)' "$key.log" >"$key.trace"
done
cmp replay_false.trace replay_true.trace
cmp replay_false.json replay_true.json

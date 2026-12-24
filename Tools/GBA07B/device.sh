#!/bin/bash
# Disposable 16K emulator only. Physical phones never receive synthetic inventory.
set -euo pipefail
export ANDROID_SERIAL=emulator-5586
g=com.midflow.ghostbubble.qa
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
focus(){ adb shell dumpsys window | grep mCurrentFocus |grep -Fq "$g/"; }
trace(){ adb logcat -d -v raw --pid="$pid" -s Unity |grep -E '^(G07|GB06_|D1_|.*Exception:|.*Error:)' >"$key.log"; }
snap(){ focus;adb exec-out screencap -p >"$key-$1.png"; }
adb shell wm size 720x1280
for key in old new 1 2 3;do
    adb shell pm clear "$g"|grep Success
    extra=(--ez gba07b true)
    case "$key" in
      old) extra=(--ez gba07b false);;
      new) ;;
      *) extra+=(--ei spellFixture "$key");;
    esac
    adb shell am start -W -n "$g/com.unity3d.player.UnityPlayerActivity" --ez artReplay true --ei qaStage 7 --ei qaSeed 1729 "${extra[@]}" >/dev/null
    sleep 9
    pid=$(adb shell pidof "$g")
    trace
    grep 'GB06_BOARD original 1729 6A43DE41' "$key.log"
    snap ready
    if [[ "$key" = old || "$key" = new ]];then
        adb exec-out cat /sdcard/Android/data/"$g"/files/anchors.json >"$key.json"
        for x in 185 451 310 565;do
            focus
            adb shell input swipe 360 881 "$x" 400 245
            sleep 1.65
            if [[ "$x" = 185 ]];then snap earned;fi
        done
        trace
        grep 'GB06_SHOT 4 21 51237D0F 6700 Ready' "$key.log"
        grep -E '^(GB06_|D1_AMMO)' "$key.log" >"$key.trace"
        if [[ "$key" = new ]];then cmp old.trace new.trace;cmp old.json new.json;fi
    else
        test "$(grep -c '^G07B fixture ' "$key.log")" = 2
        focus
        adb shell input tap 330 1210
        sleep .6
        snap selected
        focus
        adb shell input swipe 360 881 185 400 245
        sleep 2
        snap resolved
        trace
        grep '^GB06_SHOT 1 ' "$key.log"
    fi
done

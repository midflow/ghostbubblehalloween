#!/bin/bash
# Standalone disposable Android fixture. Does not set an outcome or seed a wallet.
set -eu
export ANDROID_SERIAL=emulator-5564
app=com.midflow.ghostbubble.qa
out=${1:?output}
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
mkdir "$out"
focus(){ adb shell dumpsys window |grep mCurrentFocus|grep -Fq "$app/com.unity3d.player.UnityPlayerActivity"; }
start(){
 adb shell am force-stop "$app"
 adb shell am start -W -n "$app/com.unity3d.player.UnityPlayerActivity" "$@" >/dev/null
 pid=$(adb shell pidof "$app")
 sleep 5; focus
}
log(){ adb logcat -v raw -d --pid="$pid" -s Unity|grep -E '^(GB06_|.*Exception:|.*Error:)' >"$out/$1.log"; }
tap(){ focus; adb shell input tap "$@";sleep 1; }
adb shell wm size 720x1280
for theme in original christmas;do
 adb shell am force-stop "$app"
 adb shell pm clear "$app"|grep Success
 if [[ $theme = christmas ]]; then start;tap 170 150;tap 360 696;sleep 2;fi
 start --ez artReplay true --ei qaStage 7 --ei qaSeed 1729
 sleep 2
 for x in 185 330 460 543;do
   focus; adb shell input swipe 360 881 "$x" 400 245;sleep 2
 done
 log "$theme"
 grep -q "^GB06_BOARD $theme 1729 6A43DE41" "$out/$theme.log"
 grep '^GB06_SHOT' "$out/$theme.log" >"$out/$theme.shots"
 test "$(wc -l <"$out/$theme.shots")" -eq 4
 focus;adb exec-out screencap -p >"$out/$theme.png"
 start --ez cupFixture true --ei qaStage 7 --ei qaSeed 1729
 focus
 adb shell screenrecord --time-limit 13 --bit-rate 4000000 "/data/local/tmp/g08-$theme.mp4"
 adb pull "/data/local/tmp/g08-$theme.mp4" "$out/$theme.mp4"
 sleep 1;log "$theme-cups"
 grep -c '^GB06_CATCH' "$out/$theme-cups.log"
done
cmp "$out/original.shots" "$out/christmas.shots"

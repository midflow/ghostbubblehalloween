#!/bin/bash
# Use only on the AVD reserved for GBA08. No forced victories or purchased items.
set -eu
export ANDROID_SERIAL=emulator-5564
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
out=${1:?output}
mkdir "$out"
app=com.midflow.ghostbubble.qa
focus(){ adb shell dumpsys window|grep mCurrentFocus|grep -Fq "$app/com.unity3d.player.UnityPlayerActivity"; }
tap(){ focus;adb shell input tap "$@";sleep 1; }
shot(){ focus;adb exec-out screencap -p >"$out/$key-$1.png";focus; }
start(){
 adb shell am force-stop "$app"
 adb shell am start -W -n "$app/com.unity3d.player.UnityPlayerActivity" "$@" >/dev/null
 sleep 6
 focus
}
adb shell wm size 720x1280
for job in '360 727 Precision' '560 727 Boss' '155 808 Wave' '360 808 Time' '560 808 Clear' '155 897 Survival' '155 727 Rescue'; do
 set -- $job
 key=$3
 start
 tap 360 150
 tap "$1" "$2"
 sleep 4
 shot live
 tap 650 130
 shot pause
 tap 360 910
 sleep 1
 shot resume
 focus
 adb shell input swipe 360 881 185 400 245
 sleep 2
 shot impact
 adb shell "logcat -d --pid=\$(pidof $app) -v raw -s Unity" |grep -E '^(GB_QA_|GB06_|.*Exception:|.*Error:)' >"$out/$key.log" || true
 echo "$key"
done

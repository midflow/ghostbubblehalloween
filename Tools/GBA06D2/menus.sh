#!/bin/bash
# Use immediately after device.sh returns to Original Home on the isolated 720x1280 emulator.
set -euo pipefail
export ANDROID_SERIAL=emulator-5586
g=com.midflow.ghostbubble.qa
adb start-server
for i in {1..15};do if adb get-state 2>/dev/null |grep -q device;then break;fi;sleep 1;done
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
adb shell wm size|grep -q '720x1280'
focus(){ adb shell dumpsys window |grep -F mCurrentFocus |grep -Fq "$g/"; }
snap(){ focus;adb exec-out screencap -p >screens/"$1".png; }
tap(){ focus;adb shell input tap "$1" "$2";sleep .95; }
launch(){
 adb shell am force-stop "$g"
 adb shell am start -W -n "$g"/com.unity3d.player.UnityPlayerActivity --ez artReplay true >/dev/null
 sleep 4
 focus
}
trace(){
 local pid
 pid=$(adb shell pidof "$g")
 adb logcat -d -v raw --pid="$pid" -s Unity |grep -E '^(GB06_|GB_TAP |D1_|.*Exception:|.*Error:)' >traces/"$1".log
 ! grep -E 'Exception:|Error:' traces/"$1".log
}
mode(){
 launch
 if [ "$1" = rescue ]; then snap restored;fi
 tap 531 141
 tap "$2" "$3"
 sleep 4
 snap "$1"
 trace "$1"
 grep '^GB06_BOARD christmas ' "traces/$1.log"
}
grep -q '^D1_CYCLE 49 original ' traces/cycle.log
tap 165 150
snap picker
tap 355 983
snap assistEnabled
tap 359 788
sleep 1
trace selection
grep '^GB06_APPLY christmas ' traces/selection.log
snap selected
mode rescue 158 730
tap 652 120
snap pause
tap 360 941
sleep 1
snap resumed
mode boss 560 730
mode timer 360 817
mode survival 157 902

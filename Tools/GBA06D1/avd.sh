#!/bin/bash
# Dedicated, read-only emulator. Never selects a USB transport.
set -euo pipefail
export ANDROID_SERIAL=emulator-5586
g=com.midflow.ghostbubble.qa
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
mkdir -p screens traces
focused(){ adb shell dumpsys window | grep mCurrentFocus |grep -Fq "$g/"; }
snap(){ focused;adb exec-out screencap -p >"screens/$1.png"; }
trace(){ adb logcat -d -v raw --pid="$pid" -s Unity |grep -E '^(D1_|GB06_|Exception|.*Exception:|.*Error:)' > "traces/$1.log" || true; }
start(){
 adb shell am force-stop "$g"
 adb shell am start -W -n "$g/com.unity3d.player.UnityPlayerActivity" --ez artReplay true "$@" >/dev/null
 sleep 1
 pid=$(adb shell pidof "$g")
 test -n "$pid"
}
board(){
 for i in {1..24};do
    trace "$1"
    if grep -q "^GB06_BOARD $2 $3 " "traces/$1.log";then focused;return;fi
    sleep .48
 done
 tail "traces/$1.log"
 return 1
}
capture(){
 snap "$1"
 adb exec-out cat /sdcard/Android/data/"$g"/files/anchors.json > "screens/$1.json"
}
replay(){
 local key="r$1_$2_$3"
 start --es preview "$1" --ei qaStage "$2" --ei qaSeed "$3"
 board "$key" "$1" "$3"
 if [[ "$3" == 1729 ]];then capture "$key";fi
 for x in 185 451 310 565;do
    focused
    adb shell input swipe 360 881 "$x" 400 245
    sleep 1.65
 done
 trace "$key"
 grep 'GB06_SHOT 4 ' "traces/$key.log"
}
cups(){
 local key="cup$1_$2"
 adb shell am force-stop "$g"
 adb shell wm size "$2"
 start --es preview "$1" --ei qaStage 7 --ez cupFixture true
 board "$key" "$1" 1729
 if [[ "$1_$2" == christmas_720x1280 || ( "${GBA_D2_VIDEO:-}" == 1 && "$2" == 720x1280 && "$1" != original ) ]];then
    adb shell screenrecord --time-limit 12 --bit-rate 5000000 /sdcard/d1cups.mp4 &
    local recorder=$!
 fi
 capture "$key"
 sleep 10
 if [[ -n "${recorder:-}" ]];then wait "$recorder";adb pull /sdcard/d1cups.mp4 "${GBA_D2_VIDEO:+$1}d1cups.mp4";fi
 trace "$key"
 test "$(grep -c '^GB06_CATCH ' "traces/$key.log")" = 22
 grep '^GB06_FIXTURE speed=1' "traces/$key.log"
}
case "$1" in
 cycle)
 start --ez cycle true
 for i in {1..55};do
    focused
    adb shell dumpsys meminfo "$g"|grep -E 'TOTAL PSS:|Native Heap:|Graphics:|Java Heap:|Private Other:' >>traces/mem.txt
    trace cycle
    if grep -q D1_CYCLE_DONE traces/cycle.log;then break;fi
    sleep 1
 done
 test "$(grep -c '^D1_CYCLE ' traces/cycle.log)" = 50
 snap switched
 start
 sleep 3
 snap cold
 ;;
 replay) replay "$2" "$3" "$4";;
 cups) cups "$2" "$3";;
 *) exit 2;;
esac

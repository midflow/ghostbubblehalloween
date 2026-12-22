#!/bin/bash
# Fresh read-only QA emulator only. Run from an empty evidence directory.
set -euo pipefail
export GBA_D2_VIDEO=1
export ANDROID_SERIAL=emulator-5586
app=com.midflow.ghostbubble.qa
tools="$(cd "$(dirname "$0")/.." && pwd)"
adb start-server
for i in {1..15};do if adb get-state 2>/dev/null |grep -q device;then break;fi;sleep 1;done
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
test ! -e screens
adb install -r "$1"
fresh(){ adb shell pm clear "$app" | grep Success; }
run(){ bash "$tools/GBA06D1/avd.sh" "$@"; }
fresh
adb shell wm size 720x1280
for theme in christmas classic halloween lunar_new_year original;do
 run cups "$theme" 720x1280
done
fresh
for pair in "classic 720x1600" "halloween 960x1280" "lunar_new_year 1080x1920" "christmas 1080x2400" "classic 1220x2712";do
 run cups "${pair% *}" "${pair#* }"
done
adb shell wm size 720x1280
fresh
for theme in original classic halloween lunar_new_year christmas;do
 run replay "$theme" 7 1729
done
fresh
run cycle

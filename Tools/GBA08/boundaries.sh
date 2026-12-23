#!/bin/bash
set -eu
export ANDROID_SERIAL=emulator-5586
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
app=com.midflow.ghostbubble.qa
activity=$app/com.unity3d.player.UnityPlayerActivity
out=${1:?new output}
mkdir "$out"
focus(){ adb shell dumpsys window|grep mCurrentFocus|grep -Fq "$activity"; }
start(){ adb shell am force-stop "$app"; adb shell am start -W -n "$activity" "$@" >/dev/null; sleep 6;focus; }
tap(){ focus; adb shell input tap "$@";sleep 1; }
adb shell wm size 720x1280
for theme in original christmas;do
 adb shell am force-stop "$app"
 adb shell pm clear "$app" |grep Success
 if [[ $theme = christmas ]];then start;tap 170 150; tap 360 696; sleep 2; fi
 for n in 99 100 120 149 150;do
  key="$theme-$n"
  start --ez artReplay true --ei qaStage "$n" --ei qaSeed 1729
  sleep 2
  focus
  adb exec-out screencap -p >"$out/$key.png"
  adb shell input swipe 360 881 185 400 245
  sleep 3
  adb shell "logcat -d --pid=\$(pidof $app) -v raw -s Unity" |grep -E '^(GB06_|.*Exception:|.*Error:)' >"$out/$key.log"
  grep -q "^GB06_BOARD $theme 1729" "$out/$key.log"
  grep '^GB06_SHOT 1 ' "$out/$key.log"
  sed -E 's/^GB06_BOARD [^ ]+ /GB06_BOARD /' "$out/$key.log" >"$out/$key.trace"
  if [[ $theme = christmas ]];then cmp "$out/original-$n.trace" "$out/$key.trace"; fi
 done
done

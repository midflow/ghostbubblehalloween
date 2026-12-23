#!/bin/bash
# Disposable read-only AVD at 5568. Start from clean data for each state pair.
set -eu
export ANDROID_SERIAL=emulator-5568
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
app=com.midflow.ghostbubble.qa
target=$app/com.unity3d.player.UnityPlayerActivity
out=${1:?output}
mkdir -p "$out"
focus(){ adb shell dumpsys window|grep mCurrentFocus|grep -Fq "$target"; }
tap(){ focus; adb shell input tap "$@"; sleep 1; }
start(){
 adb shell am force-stop "$app"
 adb shell am start -W -n "$target" "$@" >/dev/null
 sleep 6
 focus
}
shot(){ focus; adb exec-out screencap -p > "$out/$key-$1.png"; focus; }
for theme in original christmas; do
 for lang in en vi; do
  adb shell am force-stop "$app"
  adb shell pm clear "$app" |grep Success
  adb shell wm size 720x1280
  start
  key=$theme-$lang
  if [[ $theme = christmas ]];then
    tap 170 150
    shot picker
    tap 360 696
    sleep 1
  fi
  tap 180 1140
  if [[ $lang = vi ]];then tap 360 840; fi
  shot settings
  tap 236 1030
  shot graphics
  for size in 720x1280 720x1600 960x1280; do
    key=$theme-$lang-$size
    adb shell wm size "$size"
    start
    shot home
    if [[ $size = 720x1280 ]]; then
      tap 546 150; shot shop
      start; tap 549 1142; shot collection
      start; tap 360 840; sleep 1; shot map
    fi
    start --ez artReplay true --ei qaStage 7 --ei qaSeed 1729
    sleep 2
    shot game
    adb shell "logcat -d -v raw --pid=\$(pidof $app) -s Unity" |grep "^GB06_BOARD $theme 1729 6A43DE41" >"$out/$key.txt"
    adb exec-out cat "/sdcard/Android/data/$app/files/anchors.json" > "$out/$key.json"
    if [[ $size = 960x1280 ]];then tap 790 130;else tap 650 130;fi
    shot pause
    echo "$key captured"
  done
 done
done

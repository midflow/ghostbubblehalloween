#!/bin/bash
# Measure only the foreground QA process. No radio or account changes.
set -eu
export ANDROID_SERIAL=emulator-5572
app=com.midflow.ghostbubble.qa
activity=$app/com.unity3d.player.UnityPlayerActivity
test "$(adb shell getprop ro.kernel.qemu)" = 1
test "$(adb shell getconf PAGE_SIZE)" = 16384
out=${1:?output}
mkdir "$out"
focus(){ adb shell dumpsys window |grep mCurrentFocus|grep -Fq "$activity"; }
tap(){ focus;adb shell input tap "$@";sleep 1; }
snap(){ focus;adb exec-out screencap -p >"$out/$1.png";focus; }
sample(){ adb shell "test \"\$(pidof $app)\" = $pid && dumpsys meminfo $pid|grep 'TOTAL PSS'" |sed "s/^/$1 /" >>"$out/samples.txt"; }
adb shell wm size 720x1280
adb shell am start -W -n "$activity" >/dev/null
sleep 7
if adb shell dumpsys window|grep mCurrentFocus |grep -q ImmersiveModeConfirmation;then adb shell input tap 565 610; sleep 2; fi
pid=$(adb shell pidof "$app")
focus; sample cold
for i in 1 2 3 4;do
 tap 170 150
 sample picker$i
 if ((i%2));then target=696;else target=515;fi
 focus
 adb shell "input tap 360 $target; for k in 1 2 3 4 5 6;do test \"\$(pidof $app)\" = $pid || exit 44; dumpsys meminfo $pid|grep 'TOTAL PSS'; sleep .18;done" |sed "s/^/transition$i /" >>"$out/samples.txt"
 sleep 2; snap home$i; sample settled$i
done
adb logcat -d -v raw --pid="$pid" -s Unity|grep '^GB06_APPLY ' >"$out/switches.txt"
test "$(cut -d' ' -f2 "$out/switches.txt"|paste -sd, -)" = 'christmas,original,christmas,original'
tap 540 150
tap 483 888
sample beforeAds
tap 360 840
sleep 5
snap enabled
sample afterEnable
tap 360 625
sleep 6
snap requested
sample afterBanner
tap 360 982
sleep 3
snap closed
sample closed

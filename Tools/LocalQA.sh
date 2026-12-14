#!/usr/bin/env bash
# Only after all development checks on an isolated, offline GBQA emulator.
set -euo pipefail
source "$(dirname "$0")/GBQADevice.sh"
base=${1:?QA run}
apk="$base/local.apk"
out="$base/local-check"
mkdir "$out"
pkg=com.midflow.ghostbubblehalloween
test "$(cat "$base/offline-audit.exit")" = 0
bash Tools/AuditLocal.sh "$apk"
trap 'device shell wm size reset' EXIT
device shell wm size 720x1600
device shell am force-stop "$pkg"
device install -r "$apk"
device shell am start -W -n "$pkg/com.unity3d.player.UnityPlayerActivity" > "$out/start.txt"
sleep 8
pid=$(device shell pidof "$pkg" | tr -d '\r')
shot() { device exec-out screencap -p > "$out/$1.png"; }
shot menu
device shell input tap 205 1428
sleep 1
shot settings
device shell input tap 360 1070
sleep 1
device shell input tap 203 1237
sleep 5
shot resume
device shell input tap 360 1070
sleep 1
device shell input swipe 360 1150 346 300 360
sleep 4
device shell input tap 654 157
sleep 1
shot after
device logcat -d --pid="$pid" > "$out/logcat.txt"
if grep -E 'FATAL EXCEPTION|ANR in |E Unity|GB_TAP scene=|SHOT level=' "$out/logcat.txt"; then exit 1; fi
device shell dumpsys meminfo "$pkg" | grep 'TOTAL PSS:'

#!/usr/bin/env bash
# Run after the single-session reward checks and cold resume, starting in English.
set -euo pipefail
source "$(dirname "$0")/GBQADevice.sh"
out=${1:?fresh folder}
mkdir "$out"
pkg=com.midflow.ghostbubblehalloween
trap 'device shell wm size reset' EXIT
tap() { device shell input tap "$1" "$2"; sleep "${3:-0.65}"; }
shot() { device exec-out screencap -p > "$out/$caseName-$mode-$1.png"; }
for caseName in phone phone-vi tall-vi tall; do
    height=1600
    if [[ "$caseName" == phone* ]]; then height=1280; fi
    mid=$((height/2))
    device shell am force-stop "$pkg"
    device shell wm size "720x$height"
    device shell am start -W -n "$pkg/com.unity3d.player.UnityPlayerActivity" >/dev/null
    sleep 7
    pid=$(device shell pidof "$pkg" | tr -d '\r')
    if [[ "$caseName" == phone-vi || "$caseName" == tall ]]; then
        tap 205 "$((height*893/1000))"
        tap 360 "$((mid+166))"
        tap 360 "$((mid+270))"
    fi
    index=0
    for mode in Rescue Precision Boss Endless; do
        tap 490 "$((height*773/1000))"
        tap 360 "$((mid-220+125*index))"
        if [[ "$mode" != Endless ]]; then
            shot stages
            tap 155 "$((mid-160))"
            tap 360 "$((mid+76))"
        fi
        sleep 4
        shot start
        tap 360 "$((mid+270))"
        x=350
        # The center cluster can clear wave one immediately. Keep this shot non-terminal.
        if [[ "$mode" == Endless ]]; then x=100; fi
        device shell input swipe 360 "$((height-450))" "$x" 300 360
        sleep 3
        tap 562 61
        shot info
        tap 360 "$((height-65))"
        tap 654 61
        tap 360 "$((mid-169))"
        tap 360 "$((mid-239))"
        shot settings
        tap 360 "$((mid-239))"
        tap 360 "$((mid+270))"
        tap 360 "$((mid+90))"
        shot restart
        tap 360 "$((mid+192))"
        tap 360 "$((mid-40))"
        shot leave
        tap 360 "$((mid+44))" 4
        index=$((index+1))
    done
    device logcat -d --pid="$pid" > "$out/$caseName.log"
    python3 -B Tools/CheckProduct.py --matrix "$out/$caseName.log"
done

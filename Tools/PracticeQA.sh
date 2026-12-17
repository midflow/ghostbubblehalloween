#!/usr/bin/env bash
# Isolated GBQA only. Run after campaign capture, with level 1 completed.
set -euo pipefail
out=${1:?fresh output path}
source "$(dirname "$0")/GBQADevice.sh"
mkdir "$out"
pkg=com.midflow.ghostbubblehalloween
device shell wm size 720x1280
trap 'device shell wm size reset' EXIT
index=0
for mode in Rescue Precision Boss Endless; do
    device shell am force-stop "$pkg"
    device shell am start -W -n "$pkg/com.unity3d.player.UnityPlayerActivity" --es unity "'-campaignSeed 1729'" > "$out/$mode-start.txt"
    sleep 7
    pid=$(device shell pidof "$pkg" | tr -d '\r')
    # x=490 hits Modes with either one or two menu actions on this row.
    device shell input tap 490 989
    sleep 1
    device shell input tap "$((219+282*(index%2)))" "$((482+113*(index/2)))"
    if [[ "$mode" != Endless ]]; then
        sleep 1
        device shell input tap 360 716
    fi
    # Wait for this mode in this process, then allow the animation to settle.
    for attempt in {1..25}; do
        device logcat -d --pid="$pid" > "$out/$mode.log"
        if grep -Fq "GB_BRIEF mode=$mode level=1 opening=True" "$out/$mode.log"; then break; fi
        sleep 1
    done
    grep -F "GB_BRIEF mode=$mode level=1 opening=True" "$out/$mode.log"
    sleep 2
    device exec-out screencap -p > "$out/$mode-brief.png"
    device exec-out screencap -p > "$out/$mode.png"
    if [[ "$mode" == Endless ]]; then
        python3 -B Tools/WaveTouch.py "$out" "$pid"
    else
        for x in 350 430 346; do
            device shell input swipe 360 830 "$x" 300 360
            sleep 3
        done
    fi
    device exec-out screencap -p > "$out/$mode-after.png"
    device logcat -d --pid="$pid" > "$out/$mode.log"
    if grep -E 'E Unity|ANR in |FATAL EXCEPTION' "$out/$mode.log"; then exit 1; fi
    grep 'SHOT level=' "$out/$mode.log"
    expected=3
    if [[ "$mode" == Endless ]]; then
        expected=$((1+$(grep -c '^SHOT level=1 ' "$out/../phone-routes/wave/Endless.txt")))
        test "$expected" -ge 5
        grep -q 'GB_WAVE_CLEAR wave=1 ' "$out/$mode.log"
    fi
    test "$(grep -c 'SHOT level=' "$out/$mode.log")" -eq "$expected"
    index=$((index+1))
done

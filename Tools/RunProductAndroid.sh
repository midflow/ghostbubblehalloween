#!/bin/bash
set -euo pipefail
base=${1:?QA run}
# Requires the locally installed API 35 Google APIs arm64 image.
: "${ANDROID_HOME:?Set ANDROID_HOME to the installed SDK}"
base=$(cd "$base" && pwd)
[[ "$base" == "$PWD"/Builds/* ]] || exit 2
(cd "$base" && test "$(shasum -a 256 qa.apk | cut -d ' ' -f 1)" = "$(cut -d ' ' -f 1 sha256.txt)")
if [[ "${2:-}" == --rescue-restart ]]; then
    python3 -B Tools/PhoneModes.py "$base/phone-flame" --flame
    mkdir -p "$base/touch"
    cp -n Tools/Campaign/BossTouch1729.txt "$base/touch/Boss.txt"
elif [[ -d "$base/mode-study" ]]; then
    python3 -B Tools/PhoneModes.py "$base/phone-routes"
fi
export ANDROID_AVD_HOME="$base/avds"
mkdir -p "$ANDROID_AVD_HOME"
mkdir "$ANDROID_AVD_HOME/GBQA.avd"
printf 'path=%s/GBQA.avd\ntarget=android-35\n' "$ANDROID_AVD_HOME" > "$ANDROID_AVD_HOME/GBQA.ini"
printf 'abi.type=arm64-v8a\nhw.cpu.arch=arm64\nhw.ramSize=3072\nhw.lcd.width=720\nhw.lcd.height=1600\nhw.lcd.density=320\nimage.sysdir.1=system-images/android-35/google_apis/arm64-v8a/\ntag.id=google_apis\nhw.gpu.enabled=yes\n' > "$ANDROID_AVD_HOME/GBQA.avd/config.ini"
adb="$ANDROID_HOME/platform-tools/adb"
if "$adb" devices | grep -q emulator-5582; then exit 2; fi
"$ANDROID_HOME/emulator/emulator" -avd GBQA -port 5582 -no-window -no-audio -no-snapshot -gpu swiftshader > "$base/emu.log" 2>&1 &
pid=$!
deviceqa() { "$adb" -s emulator-5582 "$@"; }
for n in {1..100}; do
    kill -0 "$pid"
    if [[ "$(deviceqa shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" == 1 ]]; then break; fi
    sleep 1
done
test "$(deviceqa shell getprop ro.boot.qemu.avd_name | tr -d '\r')" = GBQA
deviceqa shell cmd connectivity airplane-mode enable
deviceqa shell svc wifi disable
deviceqa shell cmd connectivity airplane-mode | grep -x enabled
deviceqa install "$base/qa.apk"
source Tools/GBQADevice.sh
# Only this disposable emulator. Confirm the Android fullscreen tutorial before UI taps.
device shell settings put secure immersive_mode_confirmations confirmed
test "$(device shell settings get secure immersive_mode_confirmations | tr -d '\r')" = confirmed
if [[ "${2:-}" == --rescue-restart ]]; then
    trap 'deviceqa emu kill; wait "$pid" || true' EXIT
    python3 -B Tools/RescueRestart.py "$base"
    python3 -B Tools/CheckRescueRestart.py "$base"
    python3 -B Tools/PressureTouch.py "$base" Survival-flood
    python3 -B Tools/PressureResume.py "$base"
    exit 0
fi
for entry in phone phone-vi tall-vi tall; do
    height=1280; case "$entry" in tall*) height=1600;; esac
    mode=keep; case "$entry" in phone-vi|tall) mode=switch;; esac
    out="$base/$entry"; result=0
    bash Tools/CaptureVisualQA.sh "$out" "$height" "$mode" orbit > "$out.log" 2>&1 || result=$?
    echo "$result" > "$out.exit"; echo "$entry $result"; tail -1 "$out.log"
    if [ "$result" != 0 ]; then exit "$result"; fi
done
result=0
bash Tools/PracticeQA.sh "$base/practice" > "$base/practice.log" 2>&1 || result=$?
echo "$result" > "$base/practice.exit"
if [ "$result" != 0 ]; then exit "$result"; fi
python3 -B Tools/TestDeviceSession.py "$base"
bash Tools/ProductInteractions.sh "$base/interactions" | tee "$base/interactions-check.txt"
python3 -B Tools/CheckProduct.py "$base"
bash Tools/ModeMatrix.sh "$base/modes"
if [[ -f "$base/local.apk" ]]; then
    bash Tools/LocalQA.sh "$base" | tee "$base/local-device.txt"
fi
if [[ -d "$base/mode-study" ]]; then
    python3 -B Tools/ModeWins.py "$base" Rescue Rescue-repeat Precision Boss | tee "$base/mode-wins.txt"
fi
if [[ -d "$base/tactics" ]]; then
    python3 -B Tools/TacticsTouch.py "$base"
    python3 -B Tools/PressureTouch.py "$base" Boss-win ClearAll-win ClearAll-loss TimeAttack-win TimeAttack-loss Survival-loss
    python3 -B Tools/PressureResume.py "$base"
fi
deviceqa emu kill
wait "$pid"

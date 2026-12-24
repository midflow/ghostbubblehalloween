#!/bin/bash
# Reopen the QA process only. Requires a single authorized USB device.
set -eu
adb="${ADB:-$HOME/Library/Android/sdk/platform-tools/adb}"
app=com.midflow.ghostbubble.qa
case "${1:-}" in
    A) flag=false ;;
    B) flag=true ;;
    *) echo 'Usage: bash launch.sh A|B' >&2; exit 2 ;;
esac
"$adb" -d shell pm path "$app" | grep -q '^package:'
"$adb" -d shell am force-stop "$app"
"$adb" -d shell am start -W -n "$app/com.unity3d.player.UnityPlayerActivity" --ez gba07 "$flag"

# Shared by isolated emulator captures. Source from Bash.
: "${ANDROID_HOME:?Set Android SDK path}"
adb="$ANDROID_HOME/platform-tools/adb"
device() {
    # Unity can restart ADB during batch shutdown. Wait for the isolated target
    # before issuing input. Never retry a gesture that might have been delivered.
    local attempt
    for attempt in {1..12}; do
        if [[ "$("$adb" -s emulator-5582 get-state)" == device ]]; then
            "$adb" -s emulator-5582 "$@"
            return
        fi
        sleep 1
    done
    echo "GBQA did not reconnect" >&2
    return 1
}
[[ "$(device shell getprop ro.boot.qemu.avd_name | tr -d '\r')" == GBQA ]] || exit 2

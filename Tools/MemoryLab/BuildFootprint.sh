#!/bin/bash
# Internal Development Guest only. Build from a fresh compact Unity Gradle export.
set -euo pipefail
host=${1:?isolated Guest host}
out=${2:?new directory under Builds}
previous=${3:?previous verified Guest APK}
shift 3
: "${JAVA_HOME:?Unity bundled JDK required}"
: "${ANDROID_HOME:?Android SDK required}"
: "${UNITY_ANDROID_PLAYER:?Path to PlaybackEngines/AndroidPlayer}"
tools="$ANDROID_HOME/build-tools/36.0.0"
test -s "$previous"
test ! -e "$out"
python3 -B Tools/MemoryLab/Footprint.py "$host" "$out" "$@"
(
    cd "$out"
    "$JAVA_HOME/bin/java" -classpath "$UNITY_ANDROID_PLAYER/Tools/gradle/lib/gradle-launcher-9.3.1.jar" \
        org.gradle.launcher.GradleMain --offline --no-daemon :launcher:assembleDebug \
        :launcher:dependencies --configuration debugRuntimeClasspath
) > "$out/graph.txt" 2>&1
apk="$out/launcher/build/outputs/apk/debug/launcher-debug.apk"
python3 -B Tools/PlayIntegration/AuditGuest.py "$apk" "$tools" "$out"
python3 -B Tools/PlayIntegration/CheckClient.py "$apk" "$tools" --previous "$previous"
python3 -B Tools/AuditNative.py "$apk"
shasum -a 256 "$apk"

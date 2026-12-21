#!/usr/bin/env bash
# Compile without private graphics in an isolated tree. Never distribute this UI.
set -euo pipefail
base=$(cd "${1:?Run-QA output}" && pwd)
[[ "$base" == "$PWD"/Builds/* ]] || exit 2
runtime=$(cat "$base/source.txt")
[[ "$runtime" =~ ^[0-9a-f]{40}$ ]] || exit 2
mkdir "$base/source-only"
git archive "$runtime" Assets Packages ProjectSettings | tar -xf - -C "$base/source-only"
gate() {
    local name=$1 rc=0
    shift
    "$@" > "$base/$name.txt" 2>&1 || rc=$?
    echo "$rc" > "$base/$name.exit"
    tail -4 "$base/$name.txt"
    return "$rc"
}
gate stripped "$UNITY_EDITOR" -batchmode -quit -projectPath "$base/source-only" -buildTarget Android \
    -executeMethod CampaignAndroidBuild.BuildQaApk -localReleaseQA \
    -campaignApkOutput "$base/stripped.apk" -logFile "$base/stripped.log"
gate stripped-audit python3 Tools/AuditAndroid.py "$base/stripped.apk" "$ANDROID_HOME/build-tools/36.0.0"
gate stripped-check bash Tools/AuditLocal.sh "$base/stripped.apk"

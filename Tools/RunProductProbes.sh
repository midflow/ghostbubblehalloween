#!/usr/bin/env bash
# Run after Run-QA, before starting the emulator. Retain discovery losses.
set -euo pipefail
base=${1:?Run-QA output directory}
test "$(git rev-parse HEAD)" = "$(cat "$base/source.txt")"
run_probe() {
    local tool=$1 folder=$2 rc=0
    python3 -B "Tools/$tool.py" "$base/$folder" > "$base/$tool.txt" 2>&1 || rc=$?
    echo "$rc" > "$base/$tool.exit"
    tail -4 "$base/$tool.txt"
    return "$rc"
}
run_probe ProbePractice practice-probe || {
    # A losing first policy is a discovery result. Refuse incomplete or drifting runs.
    test -s "$base/practice-probe/summary.txt"
    for mode in Rescue Boss Precision; do
        grep -q '^CAMPAIGN_SMOKE result=' "$base/practice-probe/$mode.txt"
        if grep -q '^CONTACT_DRIFT' "$base/practice-probe/$mode.txt"; then exit 1; fi
    done
}
run_probe VerifyPractice practice-probe
run_probe RescueSeeds practice-probe
run_probe RescueContact practice-probe
run_probe PracticeSeeds practice-probe
run_probe ProbeEndless endless
run_probe ProbeHelp funded

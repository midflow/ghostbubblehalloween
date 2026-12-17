#!/bin/bash
# Disposable English GBQA only. Run after clean installation, before gameplay.
set -euo pipefail
base=${1:?fresh device evidence directory with portrait phone-routes}
variant=${2:?guest or offline}
case "$variant" in
    guest) args=(--guest);;
    offline) args=();;
    *) exit 2;;
esac
source Tools/GBQADevice.sh
test "$(device shell cmd connectivity airplane-mode | tr -d '\r')" = enabled
test ! -e "$base/profile"
touch "$base/measure"
failed=0
run_check() {
    local name=$1 rc=0
    shift
    "$@" > "$base/$name.out" 2>&1 || rc=$?
    echo "$rc" > "$base/$name.exit"
    echo "$name exit $rc"
    if ((rc)); then failed=1; fi
}
run_check Profile python3 -B Tools/GuestProfileTouch.py "$base" ${args[@]+"${args[@]}"}
run_check Flood python3 -B Tools/PressureTouch.py "$base" Survival-flood
run_check Wave python3 -B Tools/WaveRunTouch.py "$base"
if [[ "$variant" == offline ]]; then
    run_check Even python3 -B Tools/PressureResume.py "$base"
    run_check Odd python3 -B Tools/PressureResume.py "$base" --odd
    run_check Aid python3 -B Tools/SpellAidTouch.py "$base"
else
    run_check Boss python3 -B Tools/ModeWins.py "$base" Boss
fi
run_check Tall python3 -B Tools/GuestProfileTouch.py "$base" --tall-vi ${args[@]+"${args[@]}"}
exit "$failed"

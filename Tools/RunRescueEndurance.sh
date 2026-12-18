#!/bin/bash
# Single USB Xiaomi QA device. Run immediately after the three-shot probe with -qaMemory.
# The control program accepts only the calibrated Rescue 17 at seed 1729.
set -euo pipefail
out=${1:?fresh output directory}
width=${2:?expected width}
case "$width" in 720|900|1220) ;; *) exit 2;; esac
test ! -e "$out"
PYTHONPATH=Tools python3 -B - "$width" <<'PY'
import sys
from MeasureAndroidPlay import PKG,foreground,require,shell
from ReviewRescueSoak import check_surface
from RescueSoak import state
import re
foreground()
pid=shell('pidof',PKG)
require(pid.isdigit(),'expected one process')
raw=shell('logcat','-d','--pid='+pid,'-s','Unity:I')
events=re.findall(r'Unity\s*:\s*((?:SHOT |GB_(?:PERF|TAP|BRIEF|LAUNCH|END) )[^\r\n]*)',raw)
print('preflight',check_surface(events,int(sys.argv[1])))
require(state([s for s in events if not s.startswith('GB_PERF ')])==3,'three calibrated shots required')
PY
python3 -uB Tools/MeasureAndroidPlay.py "$out" --observe-minutes 20 > "$out.txt" 2>&1 &
monitor=$!
driver=''
cleanup() {
    if [[ -n "$driver" ]]; then kill "$driver" 2>/dev/null || true; fi
    if [[ -n "$monitor" ]]; then kill "$monitor" 2>/dev/null || true; fi
}
trap cleanup EXIT
sleep 4
kill -0 "$monitor"
python3 -uB Tools/RescueSoak.py --seconds 1215 > "$out-drive.txt" 2>&1 &
driver=$!
rc=0
wait "$monitor" || rc=$?
monitor=''
echo "$rc" > "$out.exit"
if [[ "$rc" != 0 ]]; then kill "$driver" 2>/dev/null || true; fi
driver_result=0
wait "$driver" || driver_result=$?
driver=''
echo "$driver_result" > "$out-drive.exit"
test "$rc" = 0
test "$driver_result" = 0
python3 -B Tools/ReviewRescueSoak.py "$out" --width "$width" --check-restarts | tee "$out-review.txt"

#!/usr/bin/env bash
set -euo pipefail
apk=${1:?non-development Android QA APK}
"$ANDROID_HOME/build-tools/36.0.0/aapt" dump badging "$apk" | awk '/^application-debuggable/{bad=1}END{exit bad}'
python3 - "$apk" <<'PY'
from pathlib import Path
import hashlib,sys,zipfile
apk=Path(sys.argv[1])
with zipfile.ZipFile(apk) as z:
    meta=z.read('assets/bin/Data/Managed/Metadata/global-metadata.dat')
    for key in ('-campaignSeed','-campaignNoBoosts','GB_TAP scene=','SHOT level='):
        if any(key.encode(enc) in meta for enc in ('utf-8','utf-16-le')):
            raise ValueError('Unexpected test argument or trace: '+key)
print('Non-development metadata checked',apk.stat().st_size,hashlib.sha256(apk.read_bytes()).hexdigest())
PY

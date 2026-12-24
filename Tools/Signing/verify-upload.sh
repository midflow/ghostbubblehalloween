#!/bin/bash
set -euo pipefail
export LC_ALL=C
cd "$(git rev-parse --show-toplevel)"
jdk="${JAVA_HOME:-$HOME/Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer/OpenJDK}"
bundle="${1:?Pass local AAB path}"
tool="$jdk/../Tools/bundletool-all-1.17.2.jar"
"$jdk/bin/java" -jar "$tool" validate --bundle="$bundle"
python3 -B Tools/PlayIntegration/CheckReleaseVariant.py "$bundle"
python3 -B Tools/AuditNative.py "$bundle"
unzip -tq "$bundle"
"$jdk/bin/java" -jar "$tool" dump manifest --bundle="$bundle" --module=base | python3 -c '
import sys,xml.etree.ElementTree as E
a="{http://schemas.android.com/apk/res/android}"
m=E.parse(sys.stdin).getroot()
if (m.get("package")!="com.midflow.ghostbubble" or m.get(a+"versionName")!="2.0.0"
    or int(m.get(a+"versionCode","0"))<1 or m.find("uses-sdk").get(a+"targetSdkVersion")!="36"
    or m.find("application").get(a+"debuggable","false")!="false"
    or "com.midflow.ghostbubblehalloween" in E.tostring(m,encoding="unicode")):
    sys.exit("Invalid relaunch manifest")
if m.get(a+"versionCode") in ("11", "12", "17"):
    permissions=[p.get(a+"name") for p in m.findall("uses-permission")]
    for required in ("com.google.android.gms.permission.AD_ID", "com.android.vending.BILLING"):
        if permissions.count(required)!=1:
            sys.exit("Production requires exactly one "+required)
    if any(p and p.startswith("android.permission.ACCESS_ADSERVICES_") for p in permissions):
        sys.exit("Unexpected AdServices permission in Production")
    print("Production advertising ID and billing permissions verified")
print(m.get("package"),m.get(a+"versionName"),m.get(a+"versionCode"))
'

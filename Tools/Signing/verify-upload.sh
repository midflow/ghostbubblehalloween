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
print(m.get("package"),m.get(a+"versionName"),m.get(a+"versionCode"))
'

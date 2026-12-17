"""Check a QA APK without installing, signing or touching a device."""
import argparse
import re
from AuditNative import audit
import subprocess
import zipfile
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("apk", type=Path)
parser.add_argument("build_tools", type=Path, help="Android SDK build-tools version directory")
args = parser.parse_args()
badging = subprocess.check_output([args.build_tools / "aapt", "dump", "badging", args.apk], text=True)
for line in badging.splitlines():
    if line.startswith(("package:", "targetSdkVersion:", "sdkVersion:", "native-code:", "uses-permission")):
        print(line)
if "package: name='com.midflow.ghostbubblehalloween'" not in badging:
    raise ValueError("Unexpected package")
permissions = set(re.findall(r"uses-permission[^:]*: name='([^']+)'", badging))
unexpected = permissions - {"android.permission.INTERNET", "android.permission.VIBRATE"}
if unexpected:
    raise ValueError(f"Review unexpected permissions {unexpected}")
subprocess.run([args.build_tools / "zipalign", "-c", "-P", "16", "4", args.apk], check=True)

with zipfile.ZipFile(args.apk) as archive:
    audit(archive)
    for name in archive.namelist():
        if re.fullmatch(r"classes\d*\.dex", name):
            data = archive.read(name)
            for marker in (b"Lcom/soomla/", b"Lorg/onepf/oms/", b"Lcom/android/vending/billing/"):
                if marker in data:
                    raise ValueError(f"Legacy store marker {marker!r} in {name}")
print("APK audit passed. Runtime on a 16 KB device requires a separate test.")

"""Check a QA APK without installing, signing or touching a device."""
import argparse
import re
import struct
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
    libraries = [name for name in archive.namelist() if name.endswith(".so")]
    if "lib/arm64-v8a/libil2cpp.so" not in libraries:
        raise ValueError("Expected an ARM64 IL2CPP APK")
    for path in libraries:
        with archive.open(path) as source:
            header = source.read(64)
            if header[:6] != b"\x7fELF\x02\x01" or struct.unpack_from("<H", header, 18)[0] != 183:
                raise ValueError(f"Expected ARM64 little endian ELF in {path}")
            source.seek(struct.unpack_from("<Q", header, 32)[0])
            size, count = struct.unpack_from("<HH", header, 54)
            loads = []
            for _ in range(count):
                kind, flags, offset, address, physical, stored, memory, align = struct.unpack_from("<II6Q", source.read(size))
                if kind == 1:
                    if align < 16384 or align & (align - 1) or (address - offset) % 16384:
                        raise ValueError(f"Unaligned LOAD segment in {path}")
                    loads.append(align)
            if not loads:
                raise ValueError(f"No LOAD segments in {path}")
            print(path, "LOAD alignment", loads)
    for name in archive.namelist():
        if re.fullmatch(r"classes\d*\.dex", name):
            data = archive.read(name)
            for marker in (b"Lcom/soomla/", b"Lorg/onepf/oms/", b"Lcom/android/vending/billing/"):
                if marker in data:
                    raise ValueError(f"Legacy store marker {marker!r} in {name}")
print("APK audit passed. Runtime on a 16 KB device requires a separate test.")

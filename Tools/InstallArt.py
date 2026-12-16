"""Verify and install the private Visual Pack v0.2 or consolidated v0.4. Never extract reference sheets."""
from pathlib import Path
import argparse
import subprocess
import sys
import tempfile
import hashlib
import json
import zipfile

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument("pack", type=Path)
args = parser.parse_args()
v04 = args.pack.name == "GhostBubble_Consolidated_Handoff_v0.4.zip"
prefix = "GhostBubble_Consolidated_Handoff_v0.4/" if v04 else ""
version = "GlossyV04" if v04 else "GlossyV02"
if v04:
    if hashlib.sha256(args.pack.read_bytes()).hexdigest() != "79a0eab27f53d1ee0027615613dcae084ec94ddf6184a0b281e275ca9ddf6615":
        raise ValueError("Unrecognized handoff")
    with tempfile.TemporaryDirectory(dir=root) as tmp, zipfile.ZipFile(args.pack) as archive:
        for tool, name in [("InstallArt.py", "GhostBubble_VisualPack_v0.2.zip"),
                           ("InstallGlyphs.py", "GhostBubble_VisualPack_v0.3_Glyphs.zip")]:
            nested = archive.extract(prefix + "previous/" + name, tmp)
            subprocess.run([sys.executable, str(root / "Tools" / tool), nested], check=True)
approved = json.loads((root / "docs/VisualPack" / ("v04.json" if v04 else "manifest.json")).read_text())
target = root / "Assets/SweetHalloween/Resources" / version
old = target.parent / "Village"
pending = {}
with zipfile.ZipFile(args.pack) as source:
    if json.loads(source.read(prefix + "manifest.json")) != approved:
        raise ValueError("Unexpected Visual Pack version")
    for entry in approved["assets"]:
        name = Path(entry["file"]).name
        if source.getinfo(prefix + entry["file"]).file_size > 4 * 1024 * 1024:
            raise ValueError(name)
        png = source.read(prefix + entry["file"])
        if hashlib.sha256(png).hexdigest() != entry["sha256"]:
            raise ValueError(name)
        pending[target / name] = png
        meta = name + ".meta"
        pending[target / meta] = (root / "Tools" / version / meta).read_bytes()
if len(pending) != (44 if v04 else 50):
    raise ValueError("Expected all distinct sprites with metadata")


def same(path, content):
    if path.suffix == ".meta":
        return [line.rstrip() for line in path.read_bytes().splitlines()] == [line.rstrip() for line in content.splitlines()]
    return path.read_bytes() == content


def previous_android_meta(path,content):
    # Compare the complete previous template. V02 originally used compression
    # 1 in its inactive Android block, V04 used 0.
    if path.suffix != ".meta" or path.parent != target:
        return False
    head,sep,tail=content.partition(b"buildTarget: Android")
    if not sep:
        return False
    # V04 backgrounds and logo migrated from the original template through
    # ETC2 to ASTC. Match the entire prior Android block before upgrading.
    if v04 and b"textureFormat: 48" in tail:
        tail=tail.replace(b"textureFormat: 48",b"textureFormat: 47",1)
        if same(path,head+sep+tail):
            return True
    if b"textureFormat: 47" not in tail:
        return False
    old_tail=tail.replace(b"textureFormat: 47",b"textureFormat: -1",1).replace(
        b"textureCompression: 1",b"textureCompression: 0" if v04 else b"textureCompression: 1",1).replace(
        b"overridden: 1",b"overridden: 0",1)
    return same(path,head+sep+old_tail)


for path, content in pending.items():
    for existing in ((path,) if v04 else (path, old / path.name)):
        if existing.is_symlink() or (existing.exists() and not same(existing, content) and not previous_android_meta(existing, content)):
            raise FileExistsError(existing)
target.mkdir(exist_ok=True)
for path, content in pending.items():
    prior = old / path.name
    if not v04 and prior.exists():
        if path.exists():
            raise FileExistsError(f"Duplicate asset {path}")
        prior.rename(path)
    elif path.exists() and not same(path,content) and previous_android_meta(path,content):
        path.write_bytes(content)
    elif not path.exists():
        with path.open("xb") as output:
            output.write(content)
print(f"Verified {len(pending)//2} Visual Pack sprites and metadata. Internal QA only.")

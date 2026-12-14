"""Verify and install the private Visual Pack v0.2. Never extract reference sheets."""
from pathlib import Path
import argparse
import hashlib
import json
import zipfile

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument("pack", type=Path)
args = parser.parse_args()
approved = json.loads((root / "docs/VisualPack/manifest.json").read_text())
target = root / "Assets/SweetHalloween/Resources/GlossyV02"
old = target.parent / "Village"
pending = {}
with zipfile.ZipFile(args.pack) as source:
    if json.loads(source.read("manifest.json")) != approved:
        raise ValueError("Unexpected Visual Pack version")
    for entry in approved["assets"]:
        name = Path(entry["file"]).name
        if source.getinfo(entry["file"]).file_size > 4 * 1024 * 1024:
            raise ValueError(name)
        png = source.read(entry["file"])
        if hashlib.sha256(png).hexdigest() != entry["sha256"]:
            raise ValueError(name)
        pending[target / name] = png
        meta = name + ".meta"
        pending[target / meta] = (root / "Tools/GlossyV02" / meta).read_bytes()
if len(pending) != 50:
    raise ValueError("Expected 25 distinct sprites with metadata")


def same(path, content):
    if path.suffix == ".meta":
        return [line.rstrip() for line in path.read_bytes().splitlines()] == [line.rstrip() for line in content.splitlines()]
    return path.read_bytes() == content


for path, content in pending.items():
    for existing in (path, old / path.name):
        if existing.is_symlink() or (existing.exists() and not same(existing, content)):
            raise FileExistsError(existing)
target.mkdir(exist_ok=True)
for path, content in pending.items():
    prior = old / path.name
    if prior.exists():
        if path.exists():
            raise FileExistsError(f"Duplicate asset {path}")
        prior.rename(path)
    elif not path.exists():
        with path.open("xb") as output:
            output.write(content)
print("Verified 25 Visual Pack sprites and metadata. Internal QA only.")

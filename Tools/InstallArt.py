"""Install local evaluation assets without extracting arbitrary archive paths."""
from pathlib import Path
import argparse
import hashlib
import json
import zipfile

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument("pack", type=Path)
args = parser.parse_args()
entries = json.loads((root / "docs/ArtStarter/manifest.json").read_text())["assets"]
target = root / "Assets/SweetHalloween/Resources/Village"
pending = {}
with zipfile.ZipFile(args.pack) as source:
    for entry in entries:
        name = Path(entry["file"]).name
        if source.getinfo(entry["file"]).file_size > 4 * 1024 * 1024:
            raise ValueError(name)
        png = source.read(entry["file"])
        if hashlib.sha256(png).hexdigest() != entry["sha256"]:
            raise ValueError(name)
        pending[target / name] = png
        meta = name + ".meta"
        pending[target / meta] = (root / "Tools/ArtStarter" / meta).read_bytes()
if len(pending) != 18:
    raise ValueError("Expected nine distinct sprites with metadata")
for path, content in pending.items():
    def normalized(data):
        return [line.rstrip() for line in data.splitlines()] if path.suffix == ".meta" else data
    if path.is_symlink() or (path.exists() and normalized(path.read_bytes()) != normalized(content)):
        raise FileExistsError(path)
for path, content in pending.items():
    if not path.exists():
        with path.open("xb") as output:
            output.write(content)
print("Verified 9 Art Starter sprites and metadata. Internal QA only.")

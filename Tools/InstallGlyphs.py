"""Install the owner-supplied V06 glyphs without publishing PNGs."""
import hashlib
import json
from pathlib import Path
import sys
import zipfile

templates = Path(__file__).resolve().parent / 'GlossyV03'
target = templates.parents[1] / 'Assets/SweetHalloween/Resources/GlossyV03'
files = {}
with zipfile.ZipFile(sys.argv[1]) as archive:
    for key, digest in json.loads((templates / 'hashes.json').read_text()).items():
        data = archive.read(key)
        if hashlib.sha256(data).hexdigest() != digest:
            raise ValueError(key)
        name = Path(key).name
        files[target / name] = data
        files[target / (name + '.meta')] = (templates / (name + '.meta')).read_bytes()
for path, data in files.items():
    if path.exists() and path.read_bytes() != data:
        raise FileExistsError(path)
target.mkdir(exist_ok=True)
for path, data in files.items():
    if not path.exists():
        path.write_bytes(data)

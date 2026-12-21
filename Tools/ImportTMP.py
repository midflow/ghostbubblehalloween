"""Install the Editor's own bundled essentials before running batch UI checks."""
import argparse
import tarfile
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("package", type=Path, nargs="?")
args = parser.parse_args()
packages = [args.package] if args.package else list(Path("Library/PackageCache").glob(
    "com.unity.ugui@*/Package Resources/TMP Essential Resources.unitypackage"))
if len(packages) != 1:
    parser.error("Pass the installed com.unity.ugui TMP Essential Resources.unitypackage")
root = Path("Assets/TextMesh Pro")
if (root / "Resources/TMP Settings.asset").is_file():
    print("Existing TMP settings retained")
    raise SystemExit
pending = {}
with tarfile.open(packages[0], "r:gz") as archive:
    files = {entry.name: entry for entry in archive if entry.isfile()}
    for name, member in files.items():
        if not name.endswith("/pathname"):
            continue
        target = Path(archive.extractfile(member).read().decode())
        if not (target == root or root in target.parents) or ".." in target.parts:
            raise ValueError(target)
        for suffix in ("", ".meta"):
            item = files.get(name[:-8] + "asset" + suffix)
            if item:
                pending[Path(str(target) + suffix)] = archive.extractfile(item).read()
if root / "Resources/TMP Settings.asset" not in pending:
    raise ValueError("Missing TMP settings")
for path, data in pending.items():
    if path.is_symlink() or (path.exists() and path.read_bytes() != data):
        raise FileExistsError(path)
for path, data in pending.items():
    path.parent.mkdir(parents=True, exist_ok=True)
    if not path.exists():
        with path.open("xb") as output:
            output.write(data)
print("Installed bundled TMP essentials", len(pending))

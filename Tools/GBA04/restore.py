"""Copy only the allowlisted external QA inputs to a clean checkout. Never overwrite."""
from pathlib import Path
import hashlib,sys
out=Path(sys.argv[1]).resolve()
files=out/'05_ARTWORK/restore'
repo=Path(__file__).resolve().parents[2]
sums={line[66:]:line[:64] for line in (out/'SHA256SUMS.txt').read_text().splitlines()}
allowed=('Assets/TextMesh Pro/', 'Assets/SweetHalloween/Resources/GlossyV02/',
         'Assets/SweetHalloween/Resources/GlossyV03/','Assets/SweetHalloween/Resources/GlossyV04/',
         'Builds/R03/fresh/Assets/GooglePlayGames/','Builds/R03/fresh/Assets/ExternalDependencyManager/',
         'Builds/R03/fresh/Assets/Plugins/Android/')
extra={'Assets/TextMesh Pro.meta','Builds/R03/fresh/Assets/Resources/BillingMode.json',
       'Builds/R03/fresh/Assets/GooglePlayGames.meta','Builds/R03/fresh/Assets/ExternalDependencyManager.meta',
       'Builds/R03/fresh/Packages/manifest.json','Builds/R03/fresh/Packages/packages-lock.json'}
pending=[]
for name,h in sums.items():
    if not name.startswith('05_ARTWORK/restore/'):continue
    f=out/name
    rel=f.relative_to(files).as_posix()
    dst=repo/rel
    if (not (rel.startswith(allowed) or rel in extra) or '..' in f.parts or
            dst.resolve()!=dst or f.resolve()!=f or hashlib.sha256(f.read_bytes()).hexdigest()!=h):
        raise ValueError(rel)
    if dst.exists():
        if dst.read_bytes()!=f.read_bytes():raise FileExistsError(dst)
    else:pending.append((f,dst))
for f,dst in pending:
    dst.parent.mkdir(exist_ok=True,parents=True)
    with dst.open('xb') as stream:stream.write(f.read_bytes())
print('restored',len(pending))

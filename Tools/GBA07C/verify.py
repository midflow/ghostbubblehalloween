import zipfile,hashlib,tempfile,json,re,csv
from collections import Counter
from pathlib import Path
from PIL import Image
root=Path('Builds/G07C/final')
out=root.parent/'GhostBubble_GBA07C_Original_UI_5260a3d.zip'
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
with zipfile.ZipFile(out,'x',zipfile.ZIP_DEFLATED) as z:
 lines=[]
 for p in sorted(root.rglob('*')):
  assert not p.is_symlink()
  if p.is_file():
   k=p.relative_to(root).as_posix()
   lines.append(f'{sha(p)}  {k}\n')
   z.write(p,k)
 z.writestr('SHA256SUMS.txt',''.join(lines))
with tempfile.TemporaryDirectory(dir=out.parent) as tmp,zipfile.ZipFile(out) as z:
 assert z.testzip() is None and len(z.namelist())==len(set(x.casefold() for x in z.namelist()))
 assert all(not Path(x).is_absolute() and '..' not in Path(x).parts for x in z.namelist())
 z.extractall(tmp)
 r=Path(tmp)
 hashes=(r/'SHA256SUMS.txt').read_text().splitlines()
 assert len(set(x[:64] for x in hashes))==len(hashes)==len(z.namelist())-1
 for line in hashes:
  p=r/line[66:]
  assert sha(p)==line[:64]
  if p.suffix=='.png':Image.open(p).verify()
 page=(r/'OWNER_REVIEW.html').read_text()
 for url in re.findall('(?:href|src)="([^"]+)"',page):
  assert ('id="'+url[1:]+'"' in page if url.startswith('#') else (r/url).is_file()),url
 assets=json.loads((r/'Data/ASSETS.json').read_text())
 assert all(sha(r/a['path'])==a['sha256'] for a in assets)
 for b in json.loads((r/'Data/BINDINGS.json').read_text()):
  assert b['asset'] in {a['id'] for a in assets} and (r/b['evidence']).exists()
 print(Counter(x['status'] for x in csv.DictReader((r/'Data/COVERAGE.csv').open())))
 print(len(hashes),out.stat().st_size,sha(out))

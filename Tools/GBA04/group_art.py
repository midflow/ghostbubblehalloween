"""Resolve only runtime sprite paths, with one atlas owner per distinct texture."""
import csv,json,hashlib
from pathlib import Path
def plan(root,host):
    art=host/'Assets/SweetHalloween/Resources'
    paths=dict(x.split('=') for x in (art/'Adventure/catalog.txt').read_text().splitlines())
    by={i['id']:i for i in json.loads((root/'ASSET_MANIFEST.json').read_text())['assets']}
    groups=json.loads((root/'metadata/ATLAS_GROUPS.json').read_text())['groups']
    seen={}
    settings={}
    with (host/'import.csv').open('w') as stream:
        report=csv.writer(stream)
        report.writerow(['id','source','binding','sha256','atlas','compression'])
        for id,binding in sorted(paths.items()):
            i=by[id]
            file=(art/binding).with_suffix(Path(i['path']).suffix)
            if not file.resolve().is_relative_to(art.resolve()) or hashlib.sha256(file.read_bytes()).hexdigest()!=i['sha256']:
                raise ValueError(id)
            spec=(i['compression'],*i['border_lbrt'])
            if settings.setdefault(file,spec)!=spec:raise ValueError(('conflicting metadata',id))
            key=i['atlas']
            if key:
                if id not in groups[key]:raise ValueError(id)
                owner=(key,i['compression'])
                if seen.setdefault(file,owner)!=owner:raise ValueError((file,owner,seen[file]))
            report.writerow([id,i['path'],binding,i['sha256'],key,i['compression']])
    (host/'textures.tsv').write_text(''.join('\t'.join([p.relative_to(host).as_posix(),*map(str,s)])+'\n' for p,s in sorted(settings.items())))
    rows=sorted((k,c,p.relative_to(host).as_posix()) for p,(k,c) in seen.items())
    (host/'atlas.tsv').write_text(''.join('\t'.join(row)+'\n' for row in rows))
    print('ART04 groups',len(groups),'textures',len(rows))
if __name__=='__main__':plan(Path('Builds/G04/art'),Path('Builds/G04/sdk'))

"""Stage only verified ART03 inputs in a disposable Android QA host."""
import csv, hashlib, json, shutil, subprocess, sys, tempfile, zipfile
from pathlib import Path
import yaml
from PIL import Image
sys.path.insert(0,'Tools')
from CampaignJourney import write_candidates
from group_art import plan

SHA='ca3b6d1328916c346f744d6e71238c43135c038b6d2ab809ed6aff7b26e5790e'
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def stage(pkg,host):
    assert host.resolve().is_relative_to(Path('Builds').resolve()) and host.name=='sdk'
    (host/'Assets/Editor').mkdir(exist_ok=True); a=host/'Assets/SweetHalloween'
    root=a/'Resources'
    with tempfile.TemporaryDirectory() as tmp:
        if pkg.is_file():
            assert digest(pkg)==SHA
            with zipfile.ZipFile(pkg) as z:z.extractall(tmp)
            pkg=Path(tmp)
        assert digest(pkg/'SHA256SUMS.txt')=='9ecafa4169e3e742011af64c70c53e1a6f2b10e5542bfff43c285fa4c7e90872' and not any(f.is_symlink() for f in pkg.rglob('*'))
        for line in (pkg/'SHA256SUMS.txt').read_text().splitlines():
            h,n=line.split('  ',1)
            assert digest(pkg/n)==h,n
        subprocess.run([sys.executable,'-B',pkg/'qa/verify_package.py'],check=True)
        items=json.loads((pkg/'ASSET_MANIFEST.json').read_text())['assets']
        assert len(set((i['theme'],i['slot']) for i in items))==len(items)==319
        assert [i['id'] for i in items]==[r['id'] for r in csv.DictReader((pkg/'ASSET_MANIFEST.csv').open(encoding='utf-8-sig'))]
        src=root/'GlossyV02/bubble_blue_moon.png.meta'
        target=root/'Adventure'
        target.mkdir(exist_ok=True)
        existing={digest(p):p for p in root.glob('GlossyV*/*.png')}
        table=[]
        for i in items:
            path=pkg/i['path']
            if not i['path'].startswith('runtime/'):
                if i['slot']=='store_launcher_icon_official_1024':
                    shutil.copy(path,host/'Assets/Editor/Official.png')
                for layer in ('Foreground','Background'):
                    if i['slot']=='store_launcher_adaptive_'+layer.lower()+'_1024':
                        shutil.copy(path,host/'Assets/Editor'/(layer+'.png'))
                continue
            rel='Adventure/'+i['theme']+'/'+i['slot']
            dest=existing.get(i['sha256'])
            if dest is None:
                dest=(root/rel).with_suffix(path.suffix)
                dest.parent.mkdir(exist_ok=True)
                shutil.copyfile(path,dest)
                m=yaml.safe_load(src.read_text())
                m['guid']=hashlib.md5(('ART03/'+rel).encode()).hexdigest()
                t=m['TextureImporter']
                t.update(spritePixelsToUnits=i['ppu'],spritePivot=dict(zip('xy',i['pivot'])),spriteBorder=dict(zip('xyzw',i['border_lbrt'])),spriteMeshType=0,alignment=9,alphaIsTransparency=int(i['alpha_range'][0]<255))
                t['spriteSheet']['spriteID']=hashlib.md5(rel.encode()).hexdigest()
                for platform in t['platformSettings']:
                    if platform['buildTarget']=='Android':
                        platform.update(overridden=1,maxTextureSize=4096,textureFormat={'ASTC_4x4':48,'ASTC_6x6':50,'ASTC_8x8':51}[i['compression']])
                Path(str(dest)+'.meta').write_text(yaml.safe_dump(m,sort_keys=False))
                existing[i['sha256']]=dest
            table.append(i['id']+'='+dest.relative_to(root).with_suffix('').as_posix())
        assert len(table)==311
        (target/'catalog.txt').write_text('\n'.join(table))
        for f in ('metadata/CAMPAIGN_MAP','VFX_SPEC'):
            shutil.copy(pkg/(f+'.json'),target/(Path(f).name+'.json'))
        plan(pkg,host)
        write_candidates(root/'Levels')
        assert all((root/'Levels'/f'{k}.txt').is_file() for k in range(1,151))
        ids=[line for p in (host/'Assets').rglob('*.meta') for line in p.read_bytes().splitlines() if line.startswith(b'guid: ')]
        assert len(set(ids))==len(ids)
        print('catalog',len(table),'reused',sum('=Glossy' in x for x in table),'IDs 1..150')
if __name__=='__main__':
    if not __debug__:raise RuntimeError('validation requires assertions')
    stage(*map(Path,sys.argv[1:]))

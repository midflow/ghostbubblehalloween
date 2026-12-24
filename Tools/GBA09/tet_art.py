"""Private reference adapter, production request inventory and incoming artwork checks."""
import csv, io, json, sys, zipfile, hashlib
from pathlib import Path
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[1]
DOC=ROOT/'docs/artwork/GBA09'
sys.path.insert(0,str(HERE.parent/'GBA06D2'))
import gemini as g
from art import Image, unique, check, profile, write, sha, NORMAL
WORLD='lunar_new_year'

def old_art(package):
    check(sha(package.read_bytes())==g.APPROVED,'wrong 06C archive')
    with zipfile.ZipFile(package) as z:
        manifest=json.loads(z.read('docs/THEME_ASSET_MANIFEST.json'),object_pairs_hook=unique)
        items={**manifest['themes'][WORLD]['assets'],**manifest['shared']['assist']}
        for key,r in items.items():
            slot='assist.'+key.split('_')[1] if key.startswith('assist_') else g.NAMES.get(key,g.logic_slot(key))
            data=z.read(r['path'])
            check(sha(data)==r['sha256'],key)
            size=r.get('size_px') or [r['width'],r['height']]
            yield dict(slot=slot,width=size[0],height=size[1],ppu=r['ppu'],pivot=r['pivot'],
                       border=r.get('border_lbrt',[0]*4)),data

def inspect_png(row,data):
    with Image.open(io.BytesIO(data)) as img:
        name=row['slot']
        check(img.format=='PNG' and img.size==(row['width'],row['height']) and not img.is_animated,name)
        img.load()
        if name in NORMAL:
            box=img.getchannel('A').point(lambda a:255 if a>=128 else 0).getbbox()
            check(box and 367<=box[2]-box[0]<=370,name)
        if name in ('cup.front','cup.back') or name.startswith(('normal.','special.')):
            check(img.mode=='RGBA' and img.getchannel('A').getextrema()==(0,255),name)

def requests(items):
    for row,_ in items:
        yield dict(**row,source='GBA06D2',batch='A',action='retain' if row['slot'].startswith('assist.') else 'review')
    for key,w,h in [('bg_menu',1080,2400),('wordmark',1280,512),('invitation',1080,540),
                    ('world_card',960,540),('owned',128,128),('limited',128,128),('map_node',176,176),
                    ('map_lock',176,176),('event_frame',792,1024),('mission_card',640,160),
                    *[('map_'+k,1080,2400) for k in ['market','lanterns','midnight']],
                    *[('boss_'+k+'_'+pose,768,768) for k in ['garden','gate','goat'] for pose in ['idle','hit','angry','defeated']],
                    *[('treasure_'+str(n).zfill(2),256,256) for n in range(1,13)],
                    *[('boo_'+k,448,448) for k in ['cheer','cast','sad','wave']],
                    *[('fx_'+k,512,512) for k in ['petal','firework','spark','envelope']]]:
        yield dict(slot=key,width=w,height=h,ppu=590 if key.startswith('boo_') else 100,pivot=[.5,.5],
                   border=[56,56,56,56] if key in ('event_frame','mission_card') else [0]*4,
                   source='proposal',batch='B' if key.startswith(('map','boss','treasure','boo_','fx_')) else 'A', action='new')

def schema(items):
    rows=list(requests(items))
    check(len(items)==49 and len({r['slot'] for r in rows})==len(rows),'inventory')
    return json.dumps(dict(world=WORLD,chapter='tet_2027',version=1,legacySHA256=g.APPROVED,
        rim512=dict(center=[256,94],radii=[125,35],occlusionY=282),assets=rows),ensure_ascii=False,indent=2)+'\n'

def prepare(package,host=None):
    items=list(old_art(package))
    for r,d in items: inspect_png(r,d)
    contract=DOC/'TET_CONTRACT.json'
    if host is None:
        contract.write_text(schema(items))
        with (DOC/'PRODUCTION.csv').open('w',newline='') as f:
            rows=list(requests(items))
            writer=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator="\n")
            writer.writeheader()
            writer.writerows(rows)
        print('reference slots',len(items),'total',len(rows))
        return
    check(contract.read_text()==schema(items),'contract drift')
    check(host.absolute()==host.resolve() and host.name=='sdk' and host.is_relative_to(ROOT/'Builds/G09'),'isolated host required')
    root=host/'Assets/SweetHalloween/Resources'
    dest=root/'Seasons'/WORLD
    check(dest.resolve()==dest and not dest.exists(),'fresh staging required')
    dest.mkdir()
    p=profile(WORLD)
    p.update(mouthX=.5,mouth=94/512,radiusX=125/512,radiusY=35/512,depth=282/512)
    for row,data in items:
        write(dest,p,row,data,root/'GlossyV02/bubble_blue_moon.png.meta')
    (dest/'skin.json').write_text(json.dumps(p,indent=2))
    print('G09 QA preview only',len(p['assets']))

def verify(folder):
    rows=json.loads((DOC/'TET_CONTRACT.json').read_text())['assets']
    check(folder.absolute()==folder.resolve() and folder.is_dir(),'folder')
    m=json.loads((folder/'delivery.json').read_text(),object_pairs_hook=unique)
    check(m['chapter']=='tet_2027' and m['version']==1 and m['batch'] in ['A','B','AB'],'batch')
    expected={r['slot']:r for r in rows if r['batch'] in m['batch'] and r['action']!='retain'}
    check(set(m['assets'])==set(expected),'slot coverage')
    for slot,row in expected.items():
        f=folder/(slot+'.png')
        check(f.resolve()==f and f.is_file() and f.stat().st_size<=32000000,slot)
        data=f.read_bytes()
        meta=m['assets'][slot]
        check(meta['sha256']==sha(data) and meta['source'].strip() and meta['license'].strip(),slot)
        check(meta['bakedText'] is False,slot)
        inspect_png(row,data)
    print(len(expected),'images matched. File validation only. See the recorded rights decision for the pinned revision.')

if __name__=='__main__':
    if sys.argv[1]=='verify': verify(Path(sys.argv[2]))
    elif sys.argv[1]=='catalog': prepare(Path(sys.argv[2]))
    elif sys.argv[1]=='qa': prepare(Path(sys.argv[2]),Path(sys.argv[3]))
    else: raise ValueError('catalog | verify | qa')

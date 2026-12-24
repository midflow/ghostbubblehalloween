"""Compare imported Guest sprite metadata with the exact production request."""
import json, csv, sys, io
from pathlib import Path
import yaml
from tet_art import Image, DOC, sha, check, inspect_png, WORLD

def audit(host,report):
    folder=host/'Assets/SweetHalloween/Resources/Seasons'/WORLD
    rows=json.loads((DOC/'TET_CONTRACT.json').read_text())['assets']
    with (DOC/'G09G.csv').open() as f: published={r['slot']:r for r in csv.DictReader(f)}
    check(len(published)==len(rows)==len(list(folder.glob('*.png')))==94,'coverage')
    keys=set()
    with report.open('x') as f:
        out=csv.writer(f,lineterminator='\n')
        out.writerow('slot width height pivot ppu border mode alpha_bounds_128 android source_digest player_digest binding'.split())
        for row in rows:
            key=row['slot']
            sprite=folder/(key.replace('.','_')+'.png')
            data=sprite.read_bytes()
            meta=yaml.safe_load(sprite.with_suffix('.png.meta').read_text())
            check(meta['guid'] not in keys,key)
            keys.add(meta['guid'])
            t=meta['TextureImporter']
            pivot=[t['spritePivot'][x] for x in 'xy']
            border=[t['spriteBorder'][x] for x in 'xyzw']
            check(pivot==row['pivot'] and border==row['border'] and t['spritePixelsToUnits']==row['ppu'],key)
            check(t['alphaIsTransparency']==1 and t['isReadable']==0 and not t['mipmaps']['enableMipMap'],key)
            android=next(i for i in t['platformSettings'] if i['buildTarget']=='Android')
            check(android['overridden'] and android['textureFormat']==(50 if key=='stage' else 48),key)
            origin=published[key]['sha256']
            if not key.startswith('assist.'):check(sha(data)==origin,key)
            inspect_png(row,data)
            with Image.open(io.BytesIO(data)) as im:
                coverage=im.getchannel('A').point(lambda a: 255 if a>=128 else 0).getbbox() if 'A' in im.getbands() else 'opaque'
                check(coverage,key)
                out.writerow([key,*im.size,pivot,row['ppu'],border,im.mode,coverage,android['textureFormat'],
                              origin,sha(data),published[key]['binding']])
    print(len(keys),'distinct sprite GUIDs and matching import settings')

if __name__=='__main__':audit(Path(sys.argv[1]),Path(sys.argv[2]))

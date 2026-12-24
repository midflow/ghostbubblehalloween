"""Check the final Unity-imported fixture, not just the supplied manifest."""
from stage_f import Path, validate, sys, check
import yaml

def verify(pack,fixture):
    rows=validate(pack)
    ids=set()
    check({p.name for p in fixture.glob('*.png')}=={r['id']+'.png' for r in rows},'unexpected files')
    for row in rows:
        path=fixture/(row['id']+'.png')
        check(path.read_bytes()==(pack/row['file']).read_bytes(),path)
        meta=yaml.safe_load(path.with_suffix('.png.meta').read_text())
        ids.add(meta['guid'])
        tex=meta['TextureImporter']
        check(tex['spritePixelsToUnits']==row['ppu'] and tex['spritePivot']==row['pivot'],path)
        check([tex['spriteBorder'][k] for k in 'xyzw']==row['borderLBRT'],path)
        check(tex['spriteMode']==1 and not tex['isReadable'] and not tex['mipmaps']['enableMipMap'],path)
    check(len(ids)==29,'duplicate GUID')
    print('PASS 29 sources, dimensions, PPU, borders, pivots and unique GUIDs')

if __name__=='__main__':verify(*map(Path,sys.argv[1:]))

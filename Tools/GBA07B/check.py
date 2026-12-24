"""Verify private art and compare two cold launches without changing inventory."""
from pathlib import Path
import sys
import yaml
from spells import read, check

def verify(source,fixture):
    root=fixture/'G07Spells'
    expected=read(source)
    check({p.stem for p in root.glob('*.png')}==set(expected),'unexpected pack contents')
    ids=set()
    for key,data in expected.items():
        check((root/(key+'.png')).read_bytes()==data,key)
        meta=yaml.safe_load((root/(key+'.png.meta')).read_text())
        ids.add(meta['guid'])
        tex=meta['TextureImporter']
        check(tex['spriteMode']==1 and tex['spritePixelsToUnits']==100 and
              tex['spritePivot']==dict(x=.5,y=.5) and tex['mipmaps']['sRGBTexture']
              and not tex['mipmaps']['enableMipMap'] and not tex['isReadable'],key)
    check(len(ids)==6,'GUID collision')
    print('Verified six unchanged private PNGs, sRGB, center pivot, 100 PPU and unique GUIDs')

def device(path):
    for ext in ('trace','json'):
        check((path/f'old.{ext}').read_bytes()==(path/f'new.{ext}').read_bytes(),ext)
    seen=set()
    for key in ('old','new','1','2','3'):
        log=(path/(key+'.log')).read_text()
        check('G07 ready 5+5' in log and 'GB06_BOARD original 1729 6A43DE41' in log,key)
        check(('G07B ready 6' in log)==(key!='old'),key)
        check('Exception:' not in log and 'Error:' not in log,key)
        if key.isdigit():
            for line in log.splitlines():
                if line.startswith('G07B fixture '):
                    seen.add(line.split()[-1])
            check('GB06_SHOT 1 ' in log,key)
    from spells import NAMES
    check(seen=={'special_'+n for n in NAMES},seen)
    print('Matched cold inputs and board anchors, six fixture icons resolved')

if __name__=='__main__':
    verify(Path(sys.argv[1]),Path(sys.argv[2]))
    if len(sys.argv)>3:device(Path(sys.argv[3]))

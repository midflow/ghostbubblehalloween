"""Check the private Guest resource subtree after Unity export."""
from pathlib import Path
import sys
import yaml
from PIL import Image, ImageChops
from stage import read, check

def verify(zip_path, fixture):
    images = read(zip_path)
    root = fixture/'G07Faces'
    check(len(list(root.glob('*.png'))) == 10, 'unexpected art')
    ids = set()
    for color, data in images.items():
        src = root/f'normal_{color}.png'
        dst = root/f'assist_{color}.png'
        check(src.read_bytes() == data, color)
        for path in (src, dst):
            meta = yaml.safe_load(path.with_suffix('.png.meta').read_text())
            ids.add(meta['guid'])
            t = meta['TextureImporter']
            check(t['spriteMode']==1 and t['spritePixelsToUnits']==560 and
                  t['spritePivot']==dict(x=.5,y=.5) and t['mipmaps']['sRGBTexture']
                  and not t['mipmaps']['enableMipMap'] and not t['isReadable'], path)
        with Image.open(src) as a, Image.open(dst) as b:
            check(a.getchannel('A').tobytes()==b.getchannel('A').tobytes(),color)
            box = ImageChops.difference(a.convert('RGB'),b.convert('RGB')).getbbox()
            check(box and min(box[:2])>50 and max(box[2:])<366, (color,box))
        print(color,'exact source, assist visible, alpha unchanged')
    check(len(ids)==10, 'duplicate GUID')

if __name__=='__main__':
    verify(*map(Path,sys.argv[1:]))

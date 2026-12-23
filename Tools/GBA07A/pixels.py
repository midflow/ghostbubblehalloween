"""Stage 7 seed 1729. Test all RGB pixels outside 45 occupied faces and the two ammo slots."""
import json
from pathlib import Path
import sys
from PIL import Image, ImageDraw, ImageChops

def inspect(root, key):
    data=json.loads((root/(key+'.json')).read_text())
    assert data['seed']==1729 and data['theme']=='original'
    log=(root/(key+'.log')).read_text()
    assert 'G07 pair 47 faces 3 colors' in log and 'GB06_BOARD original 1729 6A43DE41' in log
    a,b=[Image.open(root/f'{key}_{v}.png').convert('RGB') for v in 'AB']
    assert a.size==b.size==(data['width'],data['height'])
    diff=ImageChops.difference(a,b)
    # The legacy grid has 11 slot identities per row, with alternating half offsets.
    # Only the central 11,10,9,8,7 slots hold bubbles here.
    cells=data['cells']
    step=cells[11]['y']-cells[0]['y']
    centers=[]
    for row in range(5):
        for col in range(11-row):
            pt=cells[11*(row%2)+row//2+col]
            centers.append((pt['x'],pt['y']+step*(row-row%2)))
    centers.extend((data[k]['x'],data[k]['y']) for k in ('current','next'))
    radius=data['pixelsPerWorldUnit']*186/560+2
    footprint=diff.copy()
    sprite=ImageDraw.Draw(footprint)
    half=data['pixelsPerWorldUnit']*208/560
    draw=ImageDraw.Draw(diff)
    for x,y in centers:
        assert diff.crop((x-7,y-7,x+7,y+7)).getbbox(),(key,x,y)
        sprite.rectangle((x-half,y-half,x+half,y+half),fill=0)
        draw.ellipse((x-radius,y-radius,x+radius,y+radius),fill=0)
    count=sum(pixel!=(0,0,0) for pixel in diff.getdata())
    print(key, 'changed centers',len(centers),'outside pixels',count,'bounds',diff.getbbox(),'channel ranges',diff.getextrema())
    print(key,'outside full sprite quads',footprint.getbbox())
    return count

if __name__=='__main__':
    result=[inspect(Path(sys.argv[1]),key) for key in sys.argv[2:]]
    sys.exit(int(any(result)))

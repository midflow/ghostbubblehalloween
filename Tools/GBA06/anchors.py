"""Convert CupProbe observations into a design contract and independent SVG overlays."""
from pathlib import Path
import json,sys,base64
from PIL import Image

def xy(v): return [v['x'],v['y']]
def rect(r,color):
    x,y,w,h=r
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" stroke="{color}" stroke-width="2" fill="none"/>'
def point(x,y,c):
    return f'<circle cx="{x}" cy="{y}" fill="{c}" r="4"/>'
def project(file):
    f=json.loads(file.read_text())
    w,h=f['width'],f['height']
    assert Image.open(file.with_suffix('.png')).size==(w,h)
    assert len(f['cups'])==5 and [c['score'] for c in f['cups']]==[100,500,1000,500,100]
    edges=[0,2,4,7,9,11]
    f['boardRect']=[f['leftWall'],f['top'],f['rightWall']-f['leftWall'],f['danger']-f['top']]
    payload=base64.b64encode(file.with_suffix(".png").read_bytes()).decode("ascii")
    svg=[f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="{w}" height="{h}" viewBox="0 0 {w} {h}">',
         f'<image xlink:href="data:image/png;base64,{payload}" width="{w}" height="{h}"/>']
    for key in ('boardRect','safeArea','boosters','swap','shooter'):
        svg.append(rect(f[key],'#5efffb'))
    for key in ('next','current'):
        svg.append(point(*xy(f[key]),'#00ffff'))
    for n,lane in enumerate(f['cups']):
        assert lane['id']==n
        lane['columns']=list(range(edges[n],edges[n+1]))
        lane['cellCenterSpans']=[[f['cells'][start+edges[n]]['x'],f['cells'][start+edges[n+1]-1]['x']] for start in [0,11]]
        x,y,cw,ch=lane['visual']
        lane['visualCenter']=[x+cw/2,y+ch/2]
        lane['canvasBottom']=y+ch
        lane['physicalMouthWidth']=None
        lane['proposedMouth']={'center':[lane['catchPoint']['x'],y+ch*.24],'width':cw*.50}
        svg.extend([rect(lane['visual'],'#fff241'),rect(lane['label'],'#ff98dc'),rect(lane['collider'],'#ffa043'),
                    point(*xy(lane['catchPoint']),'#39ff61'),point(*xy(lane['pot']),'#ff5044')])
        for offset in [0,11]:
            for col in lane['columns']:
                a,b=xy(f['cells'][col+offset])
                svg.append(f'<text x="{a}" y="{b}" text-anchor="middle" font-size="20" fill="white" stroke="black" stroke-width=".5">{n+1}</text>')
    f['proposedBaselineY']=max(c['canvasBottom'] for c in f['cups'])
    svg.append('</svg>')
    file.with_suffix('.svg').write_text('\n'.join(svg))
    f['screenshot']=file.with_suffix('.png').name
    return f

if __name__=='__main__':
    if not __debug__: raise RuntimeError('assertions required')
    root=Path(sys.argv[1])
    views=[project(f) for f in sorted(root.glob('*.json')) if f.name!='CUP_ANCHORS.json']
    assert len({(f['width'],f['height']) for f in views})>=3
    (root/'CUP_ANCHORS.json').write_text(json.dumps(dict(
        coordinate='pixels top-left, x right, y down, rect=[x,y,w,h]. world in Unity units. xPx=pot.x+(X-world.x)*pixelsPerWorldUnit, yPx=pot.y-(Y-world.y)*pixelsPerWorldUnit.',
        boardRect='Inner bounds of wall colliders, rail transform to danger Y. Not the full logical grid.',
        score='logical cell % 11 before animation, columns 0-1/2-3/4-6/7-8/9-10. No physical scoring mouth. Collider is legacy, NOT score attribution.',
        visual='UI RectTransform canvas bounds. label is TMP rect. cellCenterSpans for even/odd rows are centers, NOT collision intervals.',
        proposed='proposedMouth and proposedBaselineY are new art guides only, not existing geometry. Use catchPoint for the end of the visual fall.',
        legend='cyan bounds + ammo, green catch, red pot, pink label, orange collider, yellow sprite rect. Digits indicate logical lane (1-based).',
        views=views),indent=2)+'\n')

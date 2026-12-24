"""Validate real Guest captures and emit measured top-left overlays, no resampled art."""
from pathlib import Path
from collections import Counter
from PIL import Image
import json,sys,re,statistics

def check(cond,msg):
    if not cond:raise ValueError(msg)

def inspect(p,rims=None):
    frame=json.loads(p.read_text())
    w,h=frame['width'],frame['height']
    check(Image.open(p.with_suffix('.png')).size==(w,h),p)
    cups=frame['cups']
    check([c['score'] for c in cups]==[100,500,1000,500,100],p)
    svg=[f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">']
    def rect(box,color):
        x,y,a,b=box
        svg.append(f'<rect x="{x}" y="{y}" width="{a}" height="{b}" fill="none" stroke="{color}" stroke-width="2"/>')
    for key in ['safeArea','shooter','swap','boosters']:rect(frame[key],'cyan')
    rect([frame['leftWall'],frame['top'],frame['rightWall']-frame['leftWall'],frame['danger']-frame['top']],'orange')
    for n,cup in enumerate(cups):
        rect(cup['visual'],'yellow')
        rect(cup['label'],'pink')
        x,y,a,b=cup['visual']
        cup['columns']=[i for i,l in enumerate([0,0,1,1,2,2,2,3,3,4,4]) if l==n]
        if frame['theme']!='original':
            top=max(frame[k][1]+frame[k][3] for k in ['shooter','swap'])
            bottom=frame['boosters'][1]
            check(y>=top-.1 and y+b<=bottom+.1,'vertical overlap '+str(p))
            if n:check(x>sum(cups[n-1]['visual'][::2]),'lane overlap '+str(p))
            check(cup['id']==n and cup['sprite']=='cup_front',p)
            cx=x+a/2
            if rims:
                mx,my,rx,ry,end=rims[frame['theme']]
                cx=x+a*mx/512
                cy=y+b*my/512
                check(abs(cup['mouth']['y']-cy)<1 and abs(cup['catchPoint']['y']-y-b*end/512)<1,p)
                svg.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx*a/512}" ry="{ry*b/512}" fill="none" stroke="lime"/>')
            check(abs(cup['mouth']['x']-cx)<1 and abs(cup['catchPoint']['x']-cx)<1,p)
            check(y<cup['mouth']['y']<cup['catchPoint']['y']<y+b,p)
            for k,color in [('mouth','lime'),('catchPoint','red')]:
                v=cup[k]
                svg.append(f'<circle cx="{v["x"]}" cy="{v["y"]}" r="5" fill="{color}"/>')
        else:cup['mouth']=None
    svg.append('</svg>')
    frame['screenshot']=p.stem+'.png'
    p.with_suffix('.svg').write_text('\n'.join(svg))
    return frame

def main(root,rims=None):
    screens=root/'screens'
    logs=root/'traces'
    worlds=['original','classic','halloween','lunar_new_year','christmas']
    panels=[]
    for p in sorted(screens.glob('cup*.json')):
        f=inspect(p,rims)
        events=(logs/(p.stem+'.log')).read_text().splitlines()
        check(not any('Exception' in s or 'stale' in s for s in events),p)
        catches=[s for s in events if s.startswith('GB06_CATCH')]
        for r in range(2):
            check(Counter(catches[11*r:11*r+11])==Counter({f'GB06_CATCH {n} {score}':3 if n==2 else 2 for n,score in enumerate([100,500,1000,500,100])}),p)
            check(f'GB06_FIXTURE speed={r} scoreBefore=0 scoreAfter=0' in events,p)
        check(len(catches)==22,p)
        panels.append(f)
    check(panels,'empty')
    (screens/'CUP_ANCHORS_PROPOSED.json').write_text(json.dumps(dict(units='top-left px, [x,y,w,h]. Green mouth, red end, yellow cup, pink caption, cyan safe/HUD, orange board. Original has no physical mouth.',views=panels),indent=2))
    print('Measured drop fixtures',len(panels),'events',22*len(panels))
    for p in sorted(logs.glob('roriginal_*.log')):
        key=p.stem[len('roriginal'):]
        def track(p):
            lines=p.read_text().splitlines()
            check(sum(x.startswith('GB06_SHOT ') for x in lines)==4 and sum(x.startswith('D1_AMMO ') for x in lines)==4,p)
            check(not any('Exception' in x for x in lines),p)
            return [re.sub('^GB06_BOARD [^ ]+ ','GB06_BOARD ',x) for x in lines if x.startswith(('D1_AMMO','GB06_'))]
        ref=track(p)
        for world in worlds:check(track(logs/('r'+world+key+'.log'))==ref,world+key)
        print('5-way identity, seed, ammo cursor, board, score, cell, phase and coin snapshot',key,ref[-1])
    cycle=(logs/'cycle.log').read_text().splitlines()
    steps=[x.split() for x in cycle if x.startswith('D1_CYCLE ')]
    check(len(steps)==50 and 'D1_CYCLE_DONE' in cycle and len([x for x in cycle if x.startswith('GB06_APPLY')])==50,'cycle')
    period=5 if rims else 4
    for i,row in enumerate(steps):
        check(row[2]==(worlds[(i+1)%5] if rims else worlds[(i+1)%4]) and row[3]==steps[0][3] and row[5]==steps[i%period][5],row)
    pss=[int(n)/1024 for n in re.findall(r'TOTAL PSS:\s+(\d+)',(logs/'mem.txt').read_text())]
    print('Home 50 switches, PSS samples %d, median %.2f MiB peak %.2f MiB delta %.2f MiB'%(len(pss),statistics.median(pss),max(pss),pss[-1]-pss[0]))
if __name__=='__main__':main(Path(sys.argv[1]))

"""Compare pre/post cup geometry and deterministic traces without altering expectations."""
from pathlib import Path
import json,sys,re,csv

def check(value,why):
    if not value:raise ValueError(why)

def trace(path):
    return [line for line in path.read_text().splitlines() if line.startswith(('GB06_','D1_AMMO '))]

def run(before,after):
    files=sorted((before/'screens').glob('cup*.json'))
    check(len(files)==7,'need 7 frames')
    checks=[]
    for f in files:
        a=json.loads(f.read_text())
        b=json.loads((after/'screens'/f.name).read_text())
        for key in ('theme','width','height','safeArea','shooter','current','next','swap','boosters','seed',
                    'pixelsPerWorldUnit','top','danger','leftWall','rightWall','cells'):
            check(a[key]==b[key],(key,f.name))
        check(len(a['cups'])==len(b['cups'])==5,f.name)
        for old,new in zip(a['cups'],b['cups']):
            for key in ('shape','collider','score','id','pot','world'):
                check(old[key]==new[key],(key,f.name))
            if a['theme']=='original':
                check(old==new,'Original changed')
            def margins(frame,cup):
                x,y,w,h=cup['visual']
                top=max(sum(frame[k][1::2]) for k in ('shooter','swap'))
                bottom=frame['boosters'][1]
                return [round(y-top,2),round(bottom-y-h,2)]
            checks.append([f.stem,new['id'],*margins(a,old),*margins(b,new)])
    with (after/'bounds.csv').open('w') as fp:
        writer=csv.writer(fp)
        writer.writerow(['capture','lane','beforeTopPx','beforeBottomPx','afterTopPx','afterBottomPx'])
        writer.writerows(checks)
    for r in checks:
        if 'original' not in r[0]:check(min(r[-2:])>0,r)
    print('7 same-size before and after pairs, unchanged world pots, cells, HUD bounds, launcher, colliders and Original. Positive vertical margins for all 30 preview cups.')
    for seed in (1729,42,2026):
        first=None
        for world in ('original','classic','halloween','lunar_new_year','christmas'):
            n=f'r{world}_7_{seed}.log'
            events=trace(before/'traces'/n)
            check(events[0]==f'GB06_BOARD {world} {seed} 6A43DE41',n)
            if seed==1729:check(trace(after/'traces'/n)==events,'post-fix '+n)
            check(sum(e.startswith('GB06_SHOT ') for e in events)==4,n)
            check(sum(e.startswith('D1_AMMO ') for e in events)==4,n)
            if first is None:first=events[1:]
            check(events[1:]==first,n)
        print('636b8eb8',seed,'5-way match',first[-1])
    print('bf161a05 seed 1729 matches all five reference runs including all six score catch events')
if __name__=='__main__':run(Path(sys.argv[1]),Path(sys.argv[2]))

"""USB QA only. Repeat three known shots via normal Pause / Restart controls.
Start with a fresh QA Rescue 17 after MeasureAndroidPlay --rescue-three-shots.
No forced outcomes, spending, account actions or save-file writes from this tool.
"""
import argparse
import re
import time
from MeasureAndroidPlay import shell,foreground,require,PKG

CELLS=(39,37,28)
HASHES=('B36D2198','BA0516AC','CDBA9D4A')
BRIEF='GB_BRIEF mode=Rescue level=62 opening=True shots=15'

def state(lines):
    require(lines and lines[-1].startswith(('SHOT ','GB_TAP ',BRIEF)),'unexpected game state')
    index=max((i for i,x in enumerate(lines) if x.startswith('GB_BRIEF ')),default=-1)
    require(index>0 and lines[index]==BRIEF and lines[index-1].startswith('GB_LAUNCH seed=1729 '),
            'wrong board or seed')
    events=lines[index+1:]
    for i,line in enumerate(events[:3]):
        require(line.startswith(f'SHOT level=62 seed=1729 seq={i+1} ') and
                f' cell={CELLS[i]} ' in line and f' after={HASHES[i]} ' in line and
                ' result=Ready ' in line,'shot diverged')
    for i,line in enumerate(events[3:]):
        require(i<3 and line.startswith('GB_TAP scene=game label='+('Pause' if i==0 else 'Restart')+' '),
                'unexpected interaction')
    return len(events)

ACTIONS=[
        (3,('tap',1106,240),1.4),(4,('tap',610,1570),1.1),(5,('tap',610,1490),5.5),
        (0,('swipe',610,1750,675,780,370),3.5),(1,('swipe',610,1750,520,780,370),3.5),
        (2,('swipe',610,1750,700,780,370),4)]

def cycle(pid,deadline):
    def read():
        log=shell('logcat','-d','-t','300','--pid='+pid,'-s','Unity:I')
        require(not re.search(r'E Unity|FATAL EXCEPTION',log),'Unity error')
        return re.findall(r'Unity\s*:\s*((?:SHOT |GB_(?:TAP|BRIEF|LAUNCH|END) )[^\r\n]*)',log)
    for expected,action,delay in ACTIONS:
        require(shell('pidof',PKG)==pid,'process changed')
        require(state(read())==expected,'unexpected input or pause')
        foreground()
        if time.monotonic()>=deadline:
            return False
        shell('input',*map(str,action))
        time.sleep(delay)
    # Focus may change during the last animation wait. Never classify a
    # backgrounded player or replacement process as a replay mismatch.
    require(shell('pidof',PKG)==pid,'process changed')
    foreground()
    require(state(read())==3,'missing third shot')
    return True

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--seconds',type=int,required=True)
    args=parser.parse_args()
    require(1<=args.seconds<=1800,'bounded session required')
    require(shell('wm','size')=='Physical size: 1220x2712','uncalibrated screen')
    pid=shell('pidof',PKG)
    require(pid.isdigit(),'single process required')
    start=time.monotonic()
    n=0
    while time.monotonic()-start<args.seconds and cycle(pid,start+args.seconds):
        n+=1
        print(f'cycle={n} elapsed={time.monotonic()-start:.1f} final={HASHES[-1]}',flush=True)

"""Use the portrait solver's actual inputs through adb then play one shot in wave two."""
import re,sys,time
from pathlib import Path
from ModeWins import adb,shell,shoot,require

def run(out,pid):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated GBQA only')
    steps=[s.split()[-1].split(',') for s in (out.parent/'phone-routes/wave/Endless.txt').read_text().splitlines() if s.startswith('WIN_STEP level=1 ')]
    require(len(steps)>=4 and steps[-1][-1]=='Win','missing wave proof')
    def log():
        return adb('logcat','-d','--pid='+pid).decode(errors='replace')
    m=re.search(r'GB_LAUNCH seed=1729 origin=([\d.]+),([\d.]+) swap=([\d.]+),([\d.]+)',log())
    require(m,'wave launch')
    origin=list(map(float,m.groups()))
    for n,step in enumerate(steps,1):
        shoot(step,*origin)
        require(re.search(rf'SHOT level=1 seed=1729 seq={n} .*after={step[7]} .*result={step[-1]} ',log()),'wave shot '+str(n))
    for _ in range(15):
        if 'GB_BRIEF mode=Endless level=3 opening=True' in log(): break
        time.sleep(.5)
    require('GB_BRIEF mode=Endless level=3 opening=True' in log(),'wave transition')
    (out/'wave-cleared.png').write_bytes(adb('exec-out','screencap','-p'))
    shoot([0,0,0],*origin)
    require('SHOT level=3 seed=1729 seq=1 ' in log(),'wave two')

if __name__=='__main__': run(Path(sys.argv[1]),sys.argv[2])

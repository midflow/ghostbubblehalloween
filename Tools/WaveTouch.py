"""Use the portrait solver's actual inputs through adb then play one shot in wave two."""
import re,sys,time
from pathlib import Path
from ModeWins import adb,shell,shoot,require

def run(out,pid):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated GBQA only')
    source=(out.parent/'phone-routes/wave/Endless.log').read_text(errors='replace')
    shots=re.findall(r'^SHOT level=1 seed=1729 seq=(\d+) color=(\d+) .*cell=(\d+) before=(\w+) after=(\w+) .*result=(\w+) ',source,re.M)
    plans=re.findall(r'^WIN_PLAN level=1 turn=(\d+) angle=(-?\d+) cell=(\d+)',source,re.M)
    inputs=re.findall(r'^WAVE_INPUT (.*)$',source,re.M)
    steps=[s.split(',')[:3] for s in inputs]
    if not steps:
        # Archived discovery does not log the last swap. Test a no-swap finish against
        # the recorded angle, color, contact and resulting board.
        steps=[s.split()[-1].split(',')[:3] for s in source.splitlines() if s.startswith('WIN_STEP level=1 ')]
        mask=re.findall(r'^CONTACT_PLAN level=1 turn=\d+ .*mask=(\d+)',source,re.M)[-1]
        steps.append([plans[-1][1],0,mask])
    require(len(steps)==len(plans)==len(shots)>=4 and shots[-1][-1]=='Win','missing wave proof')
    def log():
        return adb('logcat','-d','--pid='+pid).decode(errors='replace')
    m=re.search(r'GB_LAUNCH seed=1729 origin=([\d.]+),([\d.]+) swap=([\d.]+),([\d.]+)',log())
    require(m,'wave launch')
    origin=list(map(float,m.groups()))
    for n,step in enumerate(steps,1):
        shoot(step,*origin)
        actual=re.findall(r'SHOT level=1 seed=1729 seq=(\d+) color=(\d+) .*cell=(\d+) before=(\w+) after=(\w+) .*result=(\w+) ',log())
        require(actual==shots[:n],('wave shot',n,actual[-1:]))
    for _ in range(15):
        if 'GB_BRIEF mode=Endless level=3 opening=True' in log(): break
        time.sleep(.5)
    require('GB_BRIEF mode=Endless level=3 opening=True' in log(),'wave transition')
    (out/'wave-cleared.png').write_bytes(adb('exec-out','screencap','-p'))
    shoot([0,0,0],*origin)
    require('SHOT level=3 seed=1729 seq=1 ' in log(),'wave two')

if __name__=='__main__': run(Path(sys.argv[1]),sys.argv[2])

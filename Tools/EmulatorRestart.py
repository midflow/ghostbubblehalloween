"""GBQA only. Start at the first Rescue 1 restart confirmation after one known shot.
720x1280 Guest, -campaignSeed 1729 -qaMemory, swipe 360 830 350 325 370.
This functional endurance check does not measure physical phone FPS or memory."""
from pathlib import Path
import os
import re
import subprocess
import sys
import time

from ReviewRescueSoak import check_census, unity_memory
from MeasureAndroidPlay import require

PACKAGE = 'com.midflow.ghostbubblehalloween'


def shell(*args):
    return subprocess.check_output([os.environ['ANDROID_HOME']+'/platform-tools/adb',
                                    '-s','emulator-5584','shell',*map(str,args)],
                                   text=True,timeout=15).strip()


def run(out):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated GBQA only')
    require(shell('cmd connectivity airplane-mode')=='enabled','offline only')
    pid=shell('pidof',PACKAGE)
    require(pid.isdigit(),'missing game')
    out.mkdir()

    def read():
        text=shell('logcat','-d','-t','350','--pid='+pid,'-s','Unity:I')
        require(not re.search('E Unity|ANR in |FATAL EXCEPTION',text),'runtime failure')
        return re.findall(r'Unity\s*:\s*((?:GB_|SHOT )[^\r\n]*)',text)

    def gesture(*args):
        require(shell('pidof',PACKAGE)==pid,'process changed')
        require(PACKAGE+'/' in shell('dumpsys window |grep mCurrentFocus'),'game not focused')
        shell('input',*args)

    lines=read()
    first=next(s for s in reversed(lines) if s.startswith('SHOT '))
    require(first.startswith('SHOT level=1 seed=1729 seq=1 ') and 'after=2CB65BB5 ' in first,'wrong shot')
    require([s.split('label=')[1].split()[0] for s in lines if s.startswith('GB_TAP scene=game ')][-2:]==['Pause','Restart'],'confirmation required')
    start=time.monotonic()
    trace=[]
    for i in range(1,52):
        gesture('tap',360,680)
        time.sleep(7)
        lines=read()
        opening=max(j for j,s in enumerate(lines) if s.startswith('GB_BRIEF '))
        require(lines[opening]=='GB_BRIEF mode=Rescue level=1 opening=True shots=15','wrong board')
        state=lines[opening:]
        require(any(s.startswith(f'GB_CENSUS restart={i} ') for s in state),'missing restart')
        gesture('swipe',360,830,350,325,370)
        time.sleep(4)
        lines=read()
        require([s for s in lines[max(j for j,s in enumerate(lines) if s.startswith('GB_BRIEF ')):] if s.startswith('SHOT ')]==[first],'replay mismatch')
        trace.extend(state+[first])
        (out/'timeline.txt').write_text('\n'.join(trace)+'\n')
        if i<51:
            gesture('tap',652,60)
            time.sleep(1.5)
            gesture('tap',360,724)
            time.sleep(1.5)
            require([s for s in read() if s.startswith('GB_TAP ')][-1]=='GB_TAP scene=game label=Restart paused=True','confirmation')
        print(i,round(time.monotonic()-start,2),flush=True)
    check_census(trace)
    unity_memory(trace)


if __name__=='__main__':
    run(Path(sys.argv[1]))

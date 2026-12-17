"""Drop three loose pieces on a timed Survival feed, using ordinary GBQA touches."""
from pathlib import Path
import re
import sys
import time

from ModeWins import adb, shell, tap, require


def verify(text):
    turn = text.split('GB_AMMO seq=3 ')[-1]
    require('GB_AMMO seq=3 ' in text and 'GB_SURGE seq=3 fallen=3 ' in turn,
            'missing three-bubble cut')
    caught = re.findall(r'GB_CATCH cup=(\d+) points=(\d+)', turn)
    require(sorted(caught) == [('100','150'), ('100','150'), ('500','550')], caught)
    require(turn.index('GB_SURGE') < turn.index('GB_CATCH') and
            turn.rindex('GB_CATCH') < turn.index('GB_ROOF'), 'feed interrupted fall')
    require('GB_ROOF moved=34 added=11 shifted=True detached=0' in turn, 'roof drift')
    print('Three catches before the next roof, 34 retained and 11 inserted')


def run(root):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA', 'GBQA only')
    out = root/'pressure-device'
    out.mkdir(exist_ok=True)
    pkg = 'com.midflow.ghostbubblehalloween'
    shell('am','force-stop',pkg)
    shell('wm','size','720x1280')
    shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity',
          '--es','unity',"'-campaignSeed 1729'")
    time.sleep(9)
    pid = shell('pidof',pkg)
    require(pid.isdigit(), 'launch')

    def wait(key):
        for _ in range(50):
            raw = adb('logcat','-d','--pid='+pid).decode(errors='replace')
            text = '\n'.join(re.findall(r'Unity\s*:\s*((?:GB_|SHOT level=|SCORE_STEP )[^\r\n]*)',raw))
            (out/'cut.txt').write_text(text)
            require('E Unity' not in raw and 'FATAL EXCEPTION' not in raw, 'runtime error')
            if key in text:
                return text
            time.sleep(.3)
        raise ValueError(key)

    wait('GB_PERF scene=menu')
    time.sleep(1)
    tap(490,989,1.5)
    tap(360,827)
    wait('GB_BRIEF mode=Survival')
    time.sleep(1)
    for n,(x,y) in enumerate([(544,300),(176,300),(490,455)],1):
        shell('input','swipe',360,830,x,y,360)
        wait('GB_SURGE seq='+str(n)+' ')
        time.sleep(1.3)
        (out/f'cut{n}.png').write_bytes(adb('exec-out','screencap','-p'))
    verify(wait('GB_ROOF moved=34 '))


if __name__ == '__main__':
    path = Path(sys.argv[1])
    if path.is_file():
        verify(path.read_text())
    else:
        run(path)

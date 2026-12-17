"""Play a pinned Wave Run opening on the offline GBQA device, including both swaps."""
import re
import sys
import time
from pathlib import Path

from ModeWins import adb, shell, tap, shoot, require


def run(root):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','GBQA only')
    pkg='com.midflow.ghostbubblehalloween'
    out=root/'pressure-device'
    out.mkdir(exist_ok=True)
    shell('am','force-stop',pkg)
    shell('wm','size','720x1280')
    shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity','--es','unity',"'-campaignSeed 1729'")
    time.sleep(10)
    pid=shell('pidof',pkg)
    require(pid.isdigit(),'launch')

    def capture(name):
        (out/f'Wave-{name}.png').write_bytes(adb('exec-out','screencap','-p'))

    def log():
        raw=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        rows=re.findall(r'Unity\s*:\s*((?:GB_|SHOT level=|SCORE_STEP )[^\r\n]*)',raw)
        (out/'Wave.txt').write_text('\n'.join(rows)+'\n')
        require('E Unity' not in raw and 'FATAL EXCEPTION' not in raw,'Unity exception')
        return raw

    tap(490,989,2)
    tap(501,595,5)
    for _ in range(30):
        if 'GB_BRIEF mode=Endless level=1 ' in log(): break
        time.sleep(.5)
    capture('opening')
    m=re.search(r'GB_LAUNCH seed=1729 origin=([\d.]+),([\d.]+) swap=([\d.]+),([\d.]+)',log())
    require(m and 'GB_BRIEF mode=Endless level=1 ' in log(),'wave launch')
    origin=list(map(float,m.groups()))
    # Previously earned touch route. The third damaging turn now refunds one shot.
    for turn,(angle,swap,mask,board,left) in enumerate([
            (-16,1,0,'39CE8116',14),(-6,1,0,'7727F3F8',13),
            (39,0,1,'8F618E9D',13),(-15,0,0,'75E6755B',12)],1):
        shoot([angle,swap,mask],*origin)
        require(re.search(rf'SHOT level=1 seed=1729 seq={turn} .*after={board} left={left} ',log()),f'turn {turn}')
        if turn==3: capture('bonus')
    for _ in range(25):
        if 'GB_BRIEF mode=Endless level=3 ' in log(): break
        time.sleep(.5)
    require('GB_WAVE_CLEAR wave=1 ' in log() and 'GB_BRIEF mode=Endless level=3 ' in log(),'wave transition')
    capture('second')
    tap(662,61,1.2)
    tap(360,367,1)
    capture('spells')
    require('label=Special bubble paused=True' in log(),'spell menu')
    print('GBQA Wave Run opening, streak, transition and spell menu passed')


if __name__=='__main__':
    run(Path(sys.argv[1]))

"""Play a pinned Wave Run opening on the offline GBQA device, including both swaps."""
import os, subprocess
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
    if (root/"measure").exists():
        from ModeMemory import capture as sample_memory
        sample_memory(root,'Wave')
    # Previously earned touch route. The third damaging turn now refunds one shot.
    for turn,(angle,swap,mask,board,left) in enumerate([
            (-16,1,0,'39CE8116',14),(-6,1,0,'7727F3F8',13),
            (39,0,1,'8F618E9D',13),(-15,0,0,'75E6755B',12)],1):
        if turn in (3,4):
            clip='Cups' if turn==3 else 'Wave'
            video='/sdcard/GBQA-'+clip+'.mp4'
            recorder=subprocess.Popen([os.environ['ANDROID_HOME']+'/platform-tools/adb','-s','emulator-5582',
                'shell','screenrecord','--time-limit','6' if turn==3 else '10',video])
        shoot([angle,swap,mask],*origin)
        require(re.search(rf'SHOT level=1 seed=1729 seq={turn} .*after={board} left={left} ',log()),f'turn {turn}')
        if turn in (3,4):
            if turn==4: capture('transition')
            require(recorder.wait(timeout=20)==0,clip+' video')
            data=adb('exec-out','cat',video)
            require(b'moov' in data and b'mdat' in data,'incomplete recording')
            (out/(clip+'.mp4')).write_bytes(data)
        if turn==3:
            catches=re.findall(r'GB_CATCH cup=(\d+) points=(\d+)',log())
            require(sorted(catches)==[('100','100'),('500','500')],('cup mismatch',catches))
            capture('bonus')
            tap(662,61,1.2)
            tap(360,600,5)
            require('label=Save & Home paused=True' in log(),'save at bonus')
            (out/'Wave-before.txt').write_bytes((out/'Wave.txt').read_bytes())
            shell('am','force-stop',pkg)
            # No seed override on restore. Preserve the earned turn and spent rune.
            shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity')
            time.sleep(10)
            pid=shell('pidof',pkg)
            require(pid.isdigit(),'relaunch')
            tap(490,989,2)
            tap(501,595,1.5)
            capture('choice')
            tap(360,586,6)
            restored=log()
            require('label=Resume paused=False' in restored and
                    'GB_BRIEF mode=Endless level=1 opening=True shots=13' in restored and
                    'GB_WAVE_CLEAR' not in restored,'restore on third earned turn')
            capture('restored')
        if turn==4:
            require('GB_WAVE_BREAK wave=1 ' in log(),'missing wave intermission')
            require('before=8F618E9D after=75E6755B' in log(),'broken Wave checkpoint chain')
    for _ in range(25):
        if 'GB_BRIEF mode=Endless level=3 ' in log(): break
        time.sleep(.5)
    require('GB_WAVE_CLEAR wave=1 ' in log() and 'GB_BRIEF mode=Endless level=3 ' in log(),'wave transition')
    capture('second')
    tap(662,61,1.2)
    tap(360,367,1)
    capture('spells')
    require('label=Special bubble paused=True' in log(),'spell menu')
    print('GBQA Wave Run opening, streak, cold resume, transition and spell menu passed')


if __name__=='__main__':
    run(Path(sys.argv[1]))

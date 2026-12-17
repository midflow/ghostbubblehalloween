"""Discardable offline GBQA only. Earn coins, play to failure, buy three shots and cold resume."""
from pathlib import Path
import re
import sys
import time
from ModeWins import adb, shell, tap, shoot, require, run

PKG='com.midflow.ghostbubblehalloween'


def check(root):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated GBQA only')
    if '--earned' not in sys.argv:
        for mode in ('Precision','Boss'):
            run(root,mode)
    out=root/'pressure-device'
    out.mkdir(exist_ok=True)

    def log():
        raw=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        lines=re.findall(r'Unity\s*:\s*((?:GB_|SHOT level=|SCORE_STEP )[^\r\n]*)',raw)
        (out/f'Continue-{phase}.txt').write_text('\n'.join(lines)+'\n')
        require(not re.search('E Unity|ANR in |FATAL EXCEPTION',raw),'runtime error')
        return '\n'.join(lines)

    def wait(tag):
        for _ in range(32):
            data=log()
            if tag in data: return data
            time.sleep(.65)
        capture('unexpected')
        raise ValueError(tag)

    def capture(tag):
        (out/f'Continue-{tag}.png').write_bytes(adb('exec-out','screencap','-p'))

    def launch():
        shell('am','force-stop',PKG)
        shell('am','start','-W','-n',PKG+'/com.unity3d.player.UnityPlayerActivity',
              '--es','unity',"'-campaignSeed 1729'")
        return shell('pidof',PKG)

    phase='play'
    pid=launch()
    require('coins=30 tickets=0 assisted=0 pending=0' in wait('GB_PERF scene=menu '),'two earned clears')
    tap(490,989,2)
    wait('label=Modes ')
    tap(501,595,6)
    if 'GB_BRIEF mode=Endless level=1 ' not in log():
        wait('label=Wave Run')
        tap(360,772,7)
        wait('label=Start over paused=False')
    data=wait('GB_BRIEF mode=Endless level=1 ')
    origin=list(map(float,re.search(r'GB_LAUNCH seed=1729 origin=([\d.]+),([\d.]+) swap=([\d.]+),([\d.]+)',data).groups()))
    # Keep challenging the same narrow lane. Do not alter the board or outcome.
    for turn,angle in enumerate([-17]*13+[19,19,12],1):
        shoot([angle,0,0],*origin)
        shot=wait(f'SHOT level=1 seed=1729 seq={turn} ').split(f'SHOT level=1 seed=1729 seq={turn} ')[1].splitlines()[0]
        require('result=Win' not in shot,'route cleared unexpectedly')
        if 'result=Lose' in shot: break
    require('left=0 result=Lose' in shot and 'reason=shots' in wait('GB_RESULT mode=Endless'),'normal shot loss')
    last=re.search('after=(\\w+)',shot)[1]
    capture('loss')
    tap(488,958,1.5)
    capture('offer')
    wait('label=Continue paused=')
    tap(360,760,4)
    data=wait('coins=0 tickets=0 assisted=1 pending=0')
    require(data.count('pending=30')==1,'expected exactly one reservation')
    capture('relief')
    tap(662,61,1.2)
    tap(360,600,5)
    wait('label=Save & Home paused=True')
    phase='cold'
    pid=launch()
    require('coins=0 tickets=0 assisted=1 pending=0' in wait('GB_PERF scene=menu '),'debit lost')
    tap(490,989,2)
    tap(501,595,1.5)
    capture('saved')
    tap(360,586,6)
    wait('GB_BRIEF mode=Endless level=1 opening=True shots=3')
    shoot([0,0,0],*origin)
    data=wait(f'SHOT level=1 seed=1729 seq={turn+1} ')
    require(f'before={last} ' in data and 'pending=30' not in data,'replay or payment drift')
    capture('resumed')
    print('Wave loss, one coin debit, three restored shots and resumed board verified')


if __name__=='__main__':
    check(Path(sys.argv[1]))

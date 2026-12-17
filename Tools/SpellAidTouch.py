"""Consume only earned coins on a fresh, disposable GBQA profile. No purchase SDK."""
from pathlib import Path
import sys
import re
import time
from ModeWins import adb, shell, tap, require, run


def exercise(root):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','GBQA only')
    for mode in ('Precision','Boss'):
        run(root,mode)
    pkg='com.midflow.ghostbubblehalloween'
    out=root/'pressure-device'
    out.mkdir(exist_ok=True)
    def launch():
        shell('am','force-stop',pkg)
        shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity')
        time.sleep(10)
        return shell('pidof',pkg)
    def read(label):
        raw=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        require('E Unity' not in raw and 'FATAL EXCEPTION' not in raw,'Unity error')
        rows=re.findall(r'Unity\s*:\s*((?:GB_|SHOT level=|SCORE_STEP )[^\r\n]*)',raw)
        (out/f'Aid-{label}.txt').write_text('\n'.join(rows)+'\n')
        return raw
    def capture(name):
        (out/f'Aid-{name}.png').write_bytes(adb('exec-out','screencap','-p'))
    pid=launch()
    require('coins=30 tickets=0 assisted=0 pending=0' in read('earned'),'need two earned clears')
    tap(490,989,2)
    tap(501,595,8)
    if 'GB_BRIEF mode=Endless level=1 ' not in read('select'):
        require('label=Wave Run' in read('select'),'wave selection')
        tap(360,772,7)
        require('label=Start over paused=False' in read('restart'),'replace saved wave')
    require('GB_BRIEF mode=Endless level=1 ' in read('launch'),'wave launch')
    tap(662,61,1)
    tap(360,367,1)
    capture('available')
    tap(225,540,1)
    require('label=Bomb paused=True' in read('choose'),'no selection')
    capture('confirm')
    tap(360,910,1)
    require('label=Cancel paused=True' in read('cancel') and 'pending=30' not in read('cancel'),'cancel debit')
    tap(225,540,1)
    tap(360,765,1)
    capture('equipped')
    body=read('spent')
    require(body.count('coins=0 tickets=0 assisted=1 pending=30')==1 and
            'coins=0 tickets=0 assisted=1 pending=0' in body,'missing reservation or commit')
    shell('input','swipe',360,830,395,300,360)
    time.sleep(3)
    require('cast=Pumpkin+None' in read('used'),'spell not activated')
    pid=launch()
    require('coins=0 tickets=0 assisted=1 pending=0' in read('cold'),'cold debit')
    print('GBQA two earned clears, cancel, equip, cast and cold debit verified')


if __name__=='__main__':
    exercise(Path(sys.argv[1]))

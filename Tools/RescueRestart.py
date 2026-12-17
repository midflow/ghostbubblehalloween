"""Cold-launch regression for a fresh offline GBQA profile. Ordinary taps only."""
import re
import sys
import time
from pathlib import Path
import FlameTouch
import ModeWins
import PressureTouch
from ModeWins import adb, require, shell, tap

PKG='com.midflow.ghostbubblehalloween'
PROFILE=r'GB_PROFILE action=(\w+) revision=(\d+) rescue=(\d+) stars=(\d+) coins=(\d+) tickets=(\d+) assisted=(\d+) pending=(-?\d+)'

def wallet(body):
    events=re.findall(PROFILE,body)
    require(events,'missing profile events')
    return [(action,*map(int,values)) for action,*values in events]

def cold(root,name,stage,coins,tickets,assisted,shop=False,buy=False):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated emulator only')
    out=root/'restart'
    out.mkdir(exist_ok=True)
    shell('am','force-stop',PKG)
    shell('wm','size','720x1280')
    shell('am','start','-W','-n',PKG+'/com.unity3d.player.UnityPlayerActivity')
    time.sleep(9)
    pid=shell('pidof',PKG)
    require(pid.isdigit(),'startup')
    def read():
        text=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        require(not re.search('E Unity|ANR in |FATAL EXCEPTION|Progress not saved|Progress read-only',text),'save error')
        lines=re.findall(r'Unity\s*:\s*(GB_[^\r\n]*)',text)
        (out/(name+'.txt')).write_text('\n'.join(lines)+'\n')
        return text
    def capture(tag):
        (out/(name+tag+'.png')).write_bytes(adb('exec-out','screencap','-p'))
    initial=wallet(read())[0]
    require(initial[0]=='load' and initial[2:]==(stage,3,coins,tickets,assisted,0),initial)
    if shop:
        tap(513,1143)
        tap(233,978)
        capture('-shop')
        require(re.search('label=(Shop|Cửa hàng)',read()),'shop not opened')
        if buy:
            tap(360,641)
            capture('-purchased')
            require(wallet(read())[-1][2:]==(stage,3,coins-30,tickets+1,assisted,0),'ticket debit')
            tap(360,641)
            require(wallet(read())[-1][2:]==(stage,3,coins-30,tickets+1,assisted,0),'unfunded purchase')
    else:
        tap(490,989)
        capture('-menu')
        tap(219,482)
        capture('-tiles')
        require(re.search(r'label=(Ghost Rescue|Cứu ma) • '+str(stage)+'/30 ',read()),'menu unlock')
        tap(360,716,6)
        require(f'GB_BRIEF mode=Rescue level={ {2:3,4:6}[stage] } opening=True' in read(),'wrong selected stage')
    print(name,initial,flush=True)

def run(root):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated emulator only')
    inputs=root/'phone-routes'
    inputs.mkdir()
    (inputs/'Rescue.txt').write_bytes((root/'phone-flame/Rescue.txt').read_bytes())
    ModeWins.run(root,'Rescue')
    cold(root,'first',2,15,0,0)
    ModeWins.run(root,'Rescue',True)
    cold(root,'repeat',2,15,0,0)
    FlameTouch.run(root,2)
    rows=wallet((root/'flame/device.txt').read_text())
    require(any(r[2:]==(4,3,15,0,1,30) for r in rows) and rows[-1][2:]==(4,3,15,0,1,0),'coin confirmation')
    cold(root,'coins',4,15,0,1)
    PressureTouch.test(root,'Boss-win')
    cold(root,'buy',4,30,0,1,True,True)
    cold(root,'ticket',4,0,1,1,True)
    (root/'flame').rename(root/'coin-flame')
    FlameTouch.run(root,4)
    rows=wallet((root/'flame/device.txt').read_text())
    require(any(r[2:]==(4,3,0,0,2,-1) for r in rows) and rows[-1][2:]==(4,3,0,0,2,0),'ticket confirmation')
    cold(root,'spent',4,0,0,2)

if __name__=='__main__':
    run(Path(sys.argv[1]))

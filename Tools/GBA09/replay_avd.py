"""Replay generated pixel traces on an exclusive, disposable GBTet emulator only.
Install the Guest APK, apply the Tết theme and let the OS fullscreen prompt close
first. Never use a personal profile. No duplicate injection on transport loss.
"""
import hashlib
import re
import subprocess
import sys
import time
from pathlib import Path
from check_touch import load, verify, require

APP='com.midflow.ghostbubble.qa'
DEVICE='emulator-5586'

def adb(*args):
    cmd=['adb','-s',DEVICE,*map(str,args)]
    for attempt in range(3):
        try:
            return subprocess.check_output(cmd,timeout=25,stderr=subprocess.PIPE)
        except subprocess.CalledProcessError as exc:
            # All UI-changing operations are single-delivery. Retry read-only queries only.
            if attempt==2 or args[0]=='shell' and args[1] in ('input','am','wm') or b'offline' not in exc.stderr:
                raise
            subprocess.check_call(['adb','-s',DEVICE,'wait-for-device'],timeout=24)
            time.sleep(.8)

def shell(*args):
    return adb('shell',*args).decode().strip()

def guard():
    focus=next(x for x in shell('dumpsys','window').splitlines() if 'mCurrentFocus=' in x)
    require(APP+'/com.unity3d.player.UnityPlayerActivity' in focus,'Guest lost focus')

def tap(x,y,delay=.7):
    guard()
    shell('input','tap',round(x),round(y))
    time.sleep(delay)

def play(folder,out,apk):
    reference,moves,touches=load(folder)
    stage=int(reference['stage'])
    w,h=map(int,(folder/'0/screen.txt').read_text().split())
    require(stage in (1,7,13) and (w,h) in [(720,1280),(720,1600),(540,1260)],'Unsupported layout')
    require(out.resolve()==out.absolute() and out.resolve().is_relative_to(Path('Builds/G09').resolve()),'Output')
    require(adb('emu','avd','name').decode().splitlines()[0]=='GBTet' and
            shell('getprop','ro.kernel.qemu')=='1','Dedicated GBTet emulator required')
    base=shell('pm','path',APP).removeprefix('package:')
    require(re.fullmatch(r'/data/app/[a-zA-Z0-9_./~+=-]+/base.apk',base),'Package path')
    digest=hashlib.sha256(apk.read_bytes()).hexdigest()
    require(shell('sha256sum',base).split()[0]==digest,'Installed APK differs')
    out.mkdir()
    (out/'apk.sha').write_text(digest+'\n')
    shell('am','force-stop',APP)
    shell('wm','size',f'{w}x{h}')
    shell('wm','density',round(w/2.4))
    time.sleep(.8)
    shell('am','start','-W','-n',APP+'/com.unity3d.player.UnityPlayerActivity',
          '--ez','artReplay','true','--ei','qaSeed',int(reference['seed']))
    time.sleep(5)
    pid=shell('pidof',APP)
    require(pid.isdigit(),'Guest process')
    def capture(name):
        guard()
        (out/(name+'.png')).write_bytes(adb('exec-out','screencap','-p'))
    def trace():
        require(shell('pidof',APP)==pid,'Process restarted')
        data=adb('logcat','-d','-v','raw','--pid='+pid,'-s','Unity').decode(errors='replace').splitlines()
        rows=[line for line in data if line.startswith(('GB06_BOARD ','GB06_SHOT ','G09_TOUCH ','GB06_CATCH '))]
        (out/'android.log').write_text('\n'.join(rows)+'\n')
        require(not any('Exception:' in line for line in data),'Unity exception')
        return rows
    tap(w/2,h*.527,1)
    for _ in range((stage-1)//6):
        tap(w/2+w*302/824,h/2-w*403/824,1)
    capture('map')
    tap(w/2-w*226/824,h/2-w*91/824,4.5)
    capture('start')
    data=trace()
    require(data and data[0]==f"GB06_BOARD lunar_new_year {reference['seed']} {moves[0][4]}",'Opening fingerprint')
    path=out/'anchor.json'
    path.write_bytes(adb('exec-out','cat','/sdcard/Android/data/'+APP+'/files/anchors.json'))
    import json
    a=json.loads(path.read_text())
    require(a['seed']==int(reference['seed']) and (w,h)==(a['width'],a['height']) and
            a['safeArea']==[0,0,w,h] and abs(a['current']['y']-float(touches[0]['origin_y']))<.01,'Geometry')
    for turn,(touch,move) in enumerate(zip(touches,moves),1):
        if int(touch['swap']):
            tap(w*.819,a['next']['y'])
        for index in range(2):
            if int(touch['mask'])&(1<<index):
                tap(w*(.47+.234*index),h-w*.096)
        guard()
        x,y=int(touch['x']),int(touch['y'])
        require(0<x<w and 0<y<h,'Outside playfield')
        shell('input','swipe',x,y,x,y,340)
        time.sleep(1.8)
        for _ in range(6):
            hits=[r for r in trace() if r.startswith('GB06_SHOT ')]
            if len(hits)>=turn:break
            time.sleep(.55)
        match=len(hits)==turn and hits[-1].split()[2:4]==[move[5],move[7]]
        if turn in (2,3) or not match:capture('turn'+str(turn))
        require(match,f'Contact mismatch on shot {turn}')
    time.sleep(3)
    capture('result')
    verify(folder,path,out/'android.log')

if __name__=='__main__':
    play(*map(Path,sys.argv[1:]))

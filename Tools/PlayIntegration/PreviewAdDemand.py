from AdIsolation import adb,sh,PKG,require
from pathlib import Path
import time
import argparse
parser = argparse.ArgumentParser(description='GBQA 720x1600 Internal 6 only. Start each ad preview in a fresh process.')
parser.add_argument('out',type=Path)
d=parser.parse_args().out
d.mkdir(parents=True,exist_ok=False)
require(sh('getprop','ro.boot.qemu.avd_name')=='GBQA' and sh('wm','size').split()[-1]=='720x1600' and
        'versionCode=6 ' in sh('dumpsys','package',PKG),'isolated version 6')
for kind,x in [('interstitial',249),('video',471)]:
    sh('am','force-stop',PKG)
    time.sleep(2)
    sh('am','start','-W','-a','android.intent.action.MAIN','-c','android.intent.category.LAUNCHER',
       '-n',PKG+'/com.unity3d.player.UnityPlayerActivity')
    time.sleep(9)
    pid=sh('pidof',PKG)
    def events():
        log=adb('logcat','--pid='+pid,'-d','-s','GB_SAMPLE:I').decode()
        (d/(kind+'.log')).write_text(log)
        return log
    def tap(x,y):
        require(pid.isdigit() and sh('pidof',PKG)==pid and PKG+'/com.unity3d.player.UnityPlayerActivity' in sh('dumpsys window | grep mCurrentFocus'),'focus')
        sh('input','tap',str(x),str(y))
        time.sleep(1.3)
    tap(555,108)
    tap(484,1052)
    tap(360,994)
    for _ in range(15):
        if 'consent permitted' in events():break
        time.sleep(1)
    require('consent permitted' in events() and 'sdk start' not in events(),'consent')
    time.sleep(1)
    tap(x,599)
    for _ in range(20):
        if kind+' shown' in events():break
        time.sleep(1)
    log=events()
    print(log,flush=True)
    require(log.index('sdk start')<log.index('sdk ready')<log.index(kind+' requested')<log.index(kind+' shown'),'order')
    time.sleep(2)
    (d/(kind+'.png')).write_bytes(adb('exec-out','screencap','-p'))
    sh('am','force-stop',PKG)

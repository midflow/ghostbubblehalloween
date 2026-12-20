"""Release only. On GBQA compare the SDK-only control and sample banner requests."""
import argparse
import csv
import os
from pathlib import Path
import re
import subprocess
import time
from MeasureGuestMemory import read_memory, COLUMNS

PKG='com.midflow.ghostbubble'
FIELDS=COLUMNS+['TOTAL RSS','WebViews']


def renderers(text):
    # Android attributes the isolated service to its client. Never sum unrelated WebViews.
    result=set()
    for service in text.split('* ServiceRecord{')[1:]:
        if ' '+PKG+'/org.chromium.content.app.SandboxedProcessService' not in service.splitlines()[0]:
            continue
        pid=re.search(r'app=ProcessRecord\{\S+ (\d+):[^\n]*sandboxed_process',service)
        if pid:
            result.add(pid.group(1))
    return sorted(result)


def adb(*args):
    return subprocess.check_output([Path(os.environ['ANDROID_HOME'])/'platform-tools/adb','-s',
                                    'emulator-5582',*args],timeout=15)


def sh(*args):
    return adb('shell',*args).decode().strip()


def require(value,label):
    if not value:
        raise RuntimeError(label)


def run(out,arm,version):
    require(sh('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated emulator required')
    require(sh('wm','size').split()[-1]=='720x1600','expected 720x1600')
    require('versionCode='+str(version)+' ' in sh('dumpsys','package',PKG),'version mismatch')
    out.mkdir(parents=True,exist_ok=False)
    sh('am','force-stop',PKG)
    time.sleep(3)
    sh('am','start','-W','-a','android.intent.action.MAIN','-c','android.intent.category.LAUNCHER',
       '-n',PKG+'/com.unity3d.player.UnityPlayerActivity')
    time.sleep(8)
    pid=sh('pidof',PKG)
    require(pid.isdigit(),'no unique app PID')

    def focused():
        require(sh('pidof',PKG)==pid and PKG+'/' in sh('dumpsys window | grep mCurrentFocus'),'lost focus or PID')

    def tap(x,y):
        focused()
        sh('input','tap',str(x),str(y))

    def events():
        log=adb('logcat','--pid='+pid,'-d','-s','GB_SAMPLE:I').decode()
        (out/'events.log').write_text(log)
        return log

    def sample(phase,n,mark,start):
        focused()
        elapsed=time.monotonic()-start
        ident=f'{phase}-{n}-{mark}'
        service=sh('dumpsys','activity','services',PKG)
        linked=renderers(service)
        (out/(ident+'.services')).write_text(service)
        for key in [pid]+linked:
            raw=sh('dumpsys','meminfo',key)
            (out/(ident+'-'+key+'.mem')).write_text(raw)
            if key!=pid and 'TOTAL PSS:' not in raw:
                raise RuntimeError('renderer exited during sampling')
            writer.writerow([arm,phase,n,mark,round(elapsed,2),key,'app' if key==pid else 'renderer',
                             *read_memory(raw,FIELDS)])
            stream.flush()
        if mark==0 and n<=1:
            (out/(ident+'.png')).write_bytes(adb('exec-out','screencap','-p'))
        print(ident,round(elapsed,1),linked,flush=True)

    def hold(phase,n,marks):
        start=time.monotonic()
        for mark in marks:
            time.sleep(max(0,start+mark-time.monotonic()))
            sample(phase,n,mark,start)

    tap(555,108)
    time.sleep(1)
    tap(484,1052)
    time.sleep(1)
    long=(0,30,60,120)
    with (out/'samples.csv').open('x',newline='') as stream:
        writer=csv.writer(stream)
        writer.writerow(['arm','phase','cycle','mark','seconds','pid','role',*FIELDS])
        hold('before',0,long)
        require('sdk ready' not in events(),'unexpected automatic initialization')
        expected='consent permitted' if version==6 else 'sdk ready'
        tap(360,994)
        for _ in range(30):
            if expected in events():
                break
            time.sleep(1)
        require(expected in events(),'UMP or SDK not ready')
        hold('consented' if version==6 else 'initialized',0,long)
        if version==6:
            require('sdk start' not in events() and 'sdk ready' not in events(),'early SDK startup')
        for n in range(1,11):
            if n>1:
                tap(360,994)
                time.sleep(1)
            if arm=='banner':
                tap(360,752)
            time.sleep(6)
            log=events()
            if arm=='banner':
                require(log.count('banner requested')==n and 'banner loaded' in log.rsplit('banner requested',1)[1],
                        'missing banner load')
            else:
                require('banner requested' not in log,'control contaminated')
            hold('visible' if arm=='banner' else 'idle',n,long if n==1 else (0,))
            tap(360,994)
            time.sleep(1)
            require(events().count('banner released')==(n if arm=='banner' else 0),'unpaired release')
            hold('off',n,long if n in (1,10) else (0,))
    focused()


if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('out',type=Path)
    p.add_argument('arm',choices=['control','banner'])
    p.add_argument('--version',type=int,choices=[5,6],required=True)
    a=p.parse_args()
    run(a.out,a.arm,a.version)

"""Normal touches, process-specific log assertions and video on the disposable GBQA AVD."""
from CheckSurvivalFlood import verify as verify_flood
from ModeWins import adb, shell, tap, require
import math, re, sys, subprocess, os, time
from pathlib import Path

def test(root,case):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','GBQA only')
    pkg='com.midflow.ghostbubblehalloween'
    mode=case.split('-')[0]
    out=root/'pressure-device'
    out.mkdir(exist_ok=True)
    def capture(key):
        (out/f'{case}-{key}.png').write_bytes(adb('exec-out','screencap','-p'))
    shell('am','force-stop',pkg)
    shell('wm','size','720x1280')
    shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity','--es','unity',"'-campaignSeed 1729'")
    time.sleep(8)
    pid=shell('pidof',pkg)
    require(pid.isdigit(),'launch')
    def logs():
        body=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        (out/f'{case}.log').write_text(body)
        rows=re.findall(r'Unity\s*:\s*((?:GB_|SHOT level=|SCORE_STEP )[^\r\n]*)',body)
        (out/f'{case}.txt').write_text('\n'.join(rows)+'\n')
        require(not re.search('E Unity|ANR in |FATAL EXCEPTION',body),'exception')
        return body
    def wait_for(tag,seconds):
        end=time.monotonic()+seconds
        while time.monotonic()<end:
            if tag in logs(): return
            time.sleep(.55)
        capture('failure')
        raise ValueError(tag)
    # Cold install can still be loading at the first tap. Require the menu
    # and its activation before tapping a coordinate shared with Play.
    wait_for('GB_PERF scene=menu ',35)
    tap(490,989,2)
    wait_for('GB_TAP scene=menu label=Modes ',8)
    capture('menu')
    tap(*{'ClearAll':(501,708),'TimeAttack':(219,708),'Survival':(360,827),'Boss':(219,595)}[mode])
    if mode!='Survival':
        tap(155,480,2.5)
        tap(360,716,2)
    wait_for(f'GB_BRIEF mode={mode} level=1 opening=True',40)
    m=re.search(r'GB_LAUNCH seed=1729 origin=([\d.]+),([\d.]+) swap=([\d.]+),([\d.]+)',logs())
    require(m,'no launcher')
    x,y,sx,sy=map(float,m.groups())
    time.sleep(1)
    capture('brief')
    if (root/"measure").exists():
        from ModeMemory import capture as sample_memory
        sample_memory(root,case)
    require(not shell('pidof screenrecord || true'),'busy recorder')
    video='/sdcard/gb12-'+str(time.time_ns())+'.mp4'
    recorder=subprocess.Popen([os.environ['ANDROID_HOME']+'/platform-tools/adb','-s','emulator-5582',
        'shell','screenrecord','--time-limit','165','--bit-rate','1800000',video])
    time.sleep(1)
    recordpid=shell('pidof screenrecord || true')
    try:
        started=time.monotonic()
        time.sleep(.3)
        capture('start')
        if case.endswith('-win'):
            steps=[r.split()[-1].split(',') for r in (root/'touch'/f'{mode}.txt').read_text().splitlines() if r.startswith('WIN_STEP ')]
            for n,step in enumerate(steps,1):
                angle,swap,mask=map(int,step[:3])
                if swap: tap(round(sx),round(sy))
                for k in range(2):
                    if mask & (1<<k): tap([338,508][k],1212)
                targets=[]
                for yy in range(190,int(y)-150):
                    xx=round(x+(y-yy)*math.tan(math.radians(angle)))
                    if 25<=xx<695: targets.append((abs(math.degrees(math.atan2(xx-x,y-yy))-angle),xx,yy))
                _,xx,yy=min(targets)
                # The phone route detaches the clock without popping it. Wait using
                # real elapsed time only, then release the final shot near zero.
                if mode=='TimeAttack' and n==len(steps):
                    time.sleep(max(0,35.2-(time.monotonic()-started)))
                shell('input','swipe',360,830,xx,yy,360)
                wait_for(f'SHOT level=1 seed=1729 seq={n} ',14)
                require(f'after={step[7]} ' in logs(),'changed board')
                time.sleep(2.2)
                if mode=='Boss' and n==1: capture('wounded')
            if mode=='Boss':
                bars=[float(v) for v in re.findall(r'GB_BOSS damage=\d+ target=\d+ width=([0-9.]+)',logs())]
                layers=[int(v) for v in re.findall(r'GB_ARMOR layers=(\d+)',logs())]
                require(bars[0]==354 and bars[-1]==0 and any(0<v<354 for v in bars),bars)
                require(layers[0]==5 and min(layers)<5,layers)
        elif mode=='ClearAll':
            for n in range(1,11):
                shell('input','swipe',360,830,360,310,360)
                wait_for(f'SHOT level=1 seed=1729 seq={n} ',8)
                if 'GB_END' in logs(): break
                time.sleep(1)
        elif case=='Survival-flood':
            # A detachment can extend the run. Require the danger line itself,
            # and a stable reserve after every launch, independent of shot count.
            for n in range(1,51):
                # A clock feed cancels a drag. Re-aim only if a slide actually
                # intervened and the launch event proves no shot was consumed.
                for attempt in range(3):
                    data=logs()
                    if 'GB_END' in data or f'GB_AMMO seq={n} ' in data: break
                    moving=data.rfind('GB_ROOF ')>data.rfind('GB_FEED_LANDED ')
                    if moving:
                        time.sleep(.65)
                        continue
                    roofs=data.count('GB_ROOF ')
                    shell('input','swipe',360,830,395,300,360)
                    time.sleep(.45)
                    data=logs()
                    if 'GB_END' in data or f'GB_AMMO seq={n} ' in data: break
                    if data.count('GB_ROOF ')==roofs: break
                    print('Aim interrupted by feed before launch',n)
                if 'GB_END' in data: break
                wait_for(f'GB_SURGE seq={n} ',10)
                data=logs()
                if 'GB_END' in data: break
                if n==1: capture('warning')
                if n==2: capture('feed')
                time.sleep(.8)
            require('GB_SURGE seq=1 fallen=0 dry=1 feed=False' in data,'no warning')
            surge=re.search(r'GB_SURGE seq=2 fallen=0 dry=0 feed=True occupied=(\d+)',data)
            require(surge,'no active surge')
            drops=re.findall(r'GB_DROP tick=(\d+) rows=\d+ .*occupied=(\d+)',data[surge.end():])
            require(len(drops)>=2 and drops[0][0]==drops[1][0] and int(drops[1][1])==int(surge[1])+22,drops)
            data=logs()
            print(verify_flood(data))
            require('reason=line ' in data,'expected overflow while shooting')
        elif mode=='Survival':
            shell('input','swipe',360,830,395,300,360)
            wait_for('GB_DROP ',20)
            capture('drop')
        elif mode=='TimeAttack':
            tap(560,62)
            time.sleep(4)
            tap(558,1211)
        wait_for('GB_RESULT mode=',145)
        time.sleep(2)
        if case=='Survival-flood':
            from CheckPresentation import check
            print(check(logs()))
        capture('end')
        reason='clear' if case.endswith('-win') else {'TimeAttack':'time','Survival':'line','ClearAll':'shots'}[mode]
        require('reason='+reason+' ' in logs() and 'saved=True' in logs(),case)
        print(case,reason,flush=True)
    finally:
        if recorder.poll() is None and recordpid.isdigit() and shell('pidof screenrecord || true')==recordpid:
            shell('kill','-2',recordpid)
        recorder.wait(timeout=18)
        data=adb('exec-out','cat',video)
        (out/f'{case}.mp4').write_bytes(data)
        require(data[4:8]==b'ftyp' and b'moov' in data and b'mdat' in data,'invalid recording')

if __name__=='__main__':
    for case in sys.argv[2:]: test(Path(sys.argv[1]),case)

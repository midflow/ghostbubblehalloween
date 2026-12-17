"""Earn Rescue 4 on GBQA, let flame expire and redeem one earned continue."""
import os,subprocess
import re,sys,time
from pathlib import Path
from ModeWins import adb,shell,tap,shoot,require

def run(root,start=1):
    require(1<=start<=4,"select only an already earned stage")
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated emulator only')
    out=root/'flame'
    out.mkdir(exist_ok=True)
    pkg='com.midflow.ghostbubblehalloween'
    shell('am','force-stop',pkg)
    shell('wm','size','720x1280')
    shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity','--es','unity',"'-campaignSeed 1729'")
    time.sleep(9)
    pid=shell('pidof',pkg)
    require(pid.isdigit(),'player startup')
    def logs():
        text=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        (out/'device.log').write_text(text)
        require(not re.search('E Unity|ANR in |FATAL EXCEPTION',text),'runtime failure')
        rows=re.findall(r'Unity\s*:\s*((?:GB_|SHOT level=|SCORE_STEP )[^\r\n]*)',text)
        (out/'device.txt').write_text('\n'.join(rows)+'\n')
        return text
    def capture(label):
        (out/f'{label}.png').write_bytes(adb('exec-out','screencap','-p'))
    tap(490,989)
    tap(219,482)
    tap(155+102*(start-1),480)
    tap(360,716,6)
    data=(root/'phone-flame/Rescue.txt').read_text().splitlines()
    def origin():
        return list(map(float,re.findall(r'GB_LAUNCH seed=1729 origin=([\d.]+),([\d.]+) swap=([\d.]+),([\d.]+)',logs())[-1]))
    for stage,level in enumerate((1,3,7),1):
        if stage<start: continue
        require(f'GB_BRIEF mode=Rescue level={level} opening=True' in logs(),stage)
        aim=origin()
        for line in data:
            if not line.startswith(f'WIN_STEP level={level} '): continue
            step=line.split()[-1].split(',')
            shoot(step,*aim)
            turn=line.split('turn=')[1].split()[0]
            logs()
            shots=re.findall(r'^SHOT level=(\d+) seed=1729 seq=(\d+) color=(\d+) aim=\S+ cell=(-?\d+) before=(\w+) after=(\w+)',
                             (out/'device.txt').read_text(),re.M)
            expected=(str(level),turn,step[3],step[5],step[4],step[7])
            require(shots and shots[-1]==expected,(expected,shots[-1:]))
        require(f'GB_RESULT mode=Rescue stage={stage} won=True' in logs(),stage)
        print('earned',stage,flush=True)
        tap(360,835,5)
    require('GB_FLAME stage=4 left=7 max=7' in logs(),'no flame')
    aim=origin()
    capture('start')
    tap(562,61,1)
    capture('info')
    tap(553,1213,1)
    video='/sdcard/flame-'+str(time.time_ns())+'.mp4'
    record=subprocess.Popen([os.environ['ANDROID_HOME']+'/platform-tools/adb','-s','emulator-5582',
        'shell','screenrecord','--time-limit','100','--bit-rate','1800000',video])
    time.sleep(1)
    pidvideo=shell('pidof screenrecord')
    try:
        for turn in range(12):
            shoot([0,0,0],*aim)
            body=logs()
            if 'GB_RESULT mode=Rescue stage=4' in body: break
            if 'GB_FLAME stage=4 left=2 ' in body and not (out/'warning.png').exists(): capture('warning')
        capture('loss')
        require('reason=fuse ' in body and 'stage=4 won=False' in body,'expected flame loss')
        tap(488,958,1)
        capture('offer')
        tap(360,760,2)
        capture('continued')
        require(logs().count('GB_FLAME stage=4 left=7 max=7')>=2,'expected refill')
        shoot([0,0,0],*aim)
        require('GB_FLAME stage=4 left=6' in logs().rsplit('GB_FLAME stage=4 left=7',1)[-1],'next turn')
        print('Flame expired, continued, drained again',flush=True)
    finally:
        if record.poll() is None and pidvideo.isdigit() and shell('pidof screenrecord || true')==pidvideo:
            shell('kill','-2',pidvideo)
        record.wait(timeout=20)
        payload=adb('exec-out','cat',video)
        require(payload[4:8]==b'ftyp' and b'moov' in payload,'recording')
        (out/'Flame.mp4').write_bytes(payload)

if __name__=='__main__': run(Path(sys.argv[1]),int(sys.argv[2]) if len(sys.argv)>2 else 1)

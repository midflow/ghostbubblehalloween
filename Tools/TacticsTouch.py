"""Earn the first four unlocks, miss a mandatory wall and retry by Android touch."""
import re,sys,time
from pathlib import Path
from ModeWins import adb,shell,tap,shoot,require

def run(root):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated emulator only')
    out=root/'bank-touch'
    out.mkdir()
    pkg='com.midflow.ghostbubblehalloween'
    shell('am','force-stop',pkg)
    shell('wm','size','720x1280')
    shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity','--es','unity',"'-campaignSeed 1729'")
    time.sleep(7)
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
    tap(501,482)
    tap(155,480)
    tap(360,716,5)
    data=(root/'phone-routes/banks.txt').read_text().splitlines()
    for stage,level in enumerate([1,3,7,6,8],1):
        text=logs()
        require(f'GB_BRIEF mode=Precision level={level} opening=True' in text,'stage '+str(stage))
        aim=re.findall(r'GB_LAUNCH seed=1729 origin=([\d.]+),([\d.]+) swap=([\d.]+),([\d.]+)',text)
        origin=list(map(float,aim[-1]))
        if stage==5:
            capture('brief')
            capture('bank')
            shoot([0,0,0],*origin)
            text=logs()
            capture('lost')
            require('reason=bank' in text and re.search('GB_RESULT mode=Precision stage=5 won=False .*award=0 next=False',text),'wrong bank')
            tap(360,835,5)
            require(logs().count('GB_BRIEF mode=Precision level=8 opening=True')==2,'retry')
        steps=[s.split()[-1].split(',') for s in data if s.startswith(f'WIN_STEP level={level} ')]
        require(steps and steps[-1][-1]=='Win','no route')
        for n,step in enumerate(steps,1):
            shoot(step,*origin)
            text=logs().rsplit(f'GB_BRIEF mode=Precision level={level} opening=True',1)[-1]
            actual=re.findall(rf'SHOT level={level} seed=1729 seq=(\d+) .*?cell=(-?\d+) before=(\w+) after=(\w+) left=(\d+) result=(\w+)',text)
            require(len(actual)==n and actual[-1]==(str(n),step[5],step[4],step[7],step[10],step[11]),(stage,n,actual[-1:]))
        require(re.search(rf'GB_RESULT mode=Precision stage={stage} won=True .*next=True saved=True',text),stage)
        print('Precision touch',stage,len(steps),flush=True)
        if stage==4:
            tap(360,835,.25)
            for _ in range(40):
                if 'GB_BRIEF mode=Precision level=8 opening=True' in logs(): break
                time.sleep(.15)
        elif stage<5: tap(360,835,5)
    prompts=re.findall(r'GB_DIRECTION turn=\d+ prompt=(\w+)',logs().rsplit('GB_RESULT mode=Precision stage=5 won=False',1)[-1])
    require(prompts==['RIGHT','FREE','LEFT'],prompts)
    capture('won')

if __name__=='__main__': run(Path(sys.argv[1]))

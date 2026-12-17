"""Replay earned Play Mode inputs by ordinary screen taps on the isolated Android QA emulator."""
import math,os,re,subprocess,sys,time
from pathlib import Path
from CheckPhysicsReplay import require

def adb(*args):
    return subprocess.check_output([os.environ['ANDROID_HOME']+'/platform-tools/adb','-s','emulator-5582',*map(str,args)],timeout=40)
def shell(*args):
    return adb('shell',*args).decode().strip()
def tap(x,y,delay=.8):
    shell('input','tap',x,y)
    time.sleep(delay)

def shoot(step,x,y,sx,sy):
    angle,swap,mask=map(int,step[:3])
    if swap: tap(round(sx),round(sy))
    for k in range(2):
        if mask & (1<<k): tap([338,508][k],1212)
    # Find the closest representable integer touch along the same ray.
    candidates=[]
    for yy in range(190,int(y)-150):
        xx=round(x+(y-yy)*math.tan(math.radians(angle)))
        if 25<=xx<695:
            candidates.append((abs(math.degrees(math.atan2(xx-x,y-yy))-angle),xx,yy))
    _,xx,yy=min(candidates)
    shell('input','swipe',360,830,xx,yy,360)
    time.sleep(3)

def run(root,mode,replay=False,vietnamese=False):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated emulator only')
    pkg='com.midflow.ghostbubblehalloween'
    out=root/'mode-wins'
    out.mkdir(exist_ok=True)
    name=mode+('-repeat' if replay else '')
    def capture(label):
        (out/f'{name}-{label}.png').write_bytes(adb('exec-out','screencap','-p'))
    shell('am','force-stop',pkg)
    shell('wm','size','720x1280')
    shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity','--es','unity',"'-campaignSeed 1729'")
    time.sleep(7)
    pid=shell('pidof',pkg)
    require(pid.isdigit(),'player startup')
    def logs():
        text=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        (out/f'{name}.log').write_text(text)
        require(not re.search('E Unity|ANR in |FATAL EXCEPTION',text),'runtime failure')
        rows=re.findall(r'Unity\s*:\s*((?:GB_|SHOT level=|SCORE_STEP )[^\r\n]*)',text)
        (out/f'{name}.txt').write_text('\n'.join(rows)+'\n')
        return text
    if replay or mode=='Precision' and vietnamese:
        tap(205,1143)
        tap(360,806)
        tap(360,910)
    tap(490,989)
    tap(*{'Rescue':(219,482),'Precision':(501,482),'Boss':(219,595)}[mode])
    tap(155,480)
    tap(360,716,5)
    text=logs()
    m=re.search(r'GB_LAUNCH seed=1729 origin=([\d.]+),([\d.]+) swap=([\d.]+),([\d.]+)',text)
    if replay: require('vi=True' in text,'Vietnamese replay')
    require(m and f'GB_BRIEF mode={mode} level=1 opening=True' in text,'expected a seeded first stage')
    x,y,sx,sy=map(float,m.groups())
    if (root/"measure").exists():
        from ModeMemory import capture as sample_memory
        sample_memory(root,name)
    path=root/f'phone-routes/{mode}.txt'
    routes=[s.split()[-1].split(',') for s in path.read_text().splitlines() if s.startswith('WIN_STEP level=1 ')]
    require(routes and routes[-1][-1]=='Win','missing proof')
    recorder=None
    for n,step in enumerate(routes,1):
        if name=='Rescue' and n==len(routes)-1:
            # Only the last two shots and result in the disposable emulator.
            video='/sdcard/gb-rescue-'+str(time.time_ns())+'.mp4'
            recorder=subprocess.Popen([os.environ['ANDROID_HOME']+'/platform-tools/adb','-s','emulator-5582',
                'shell','screenrecord','--time-limit','12','--bit-rate','4000000',video])
            time.sleep(.6)
        shoot(step,x,y,sx,sy)
        text=logs()
        if mode=='Boss' and n==1: capture('wounded')
        actual=re.findall(r'SHOT level=1 seed=1729 seq=(\d+) .*?cell=(-?\d+) before=(\w+) after=(\w+) left=(\d+) result=(\w+)',text)
        require(len(actual)==n and actual[-1]==(str(n),step[5],step[4],step[7],step[10],step[11]),(mode,n,actual[-1:]))
    if mode=='Boss':
        bars=[float(v) for v in re.findall(r'GB_BOSS damage=\d+ target=\d+ width=([0-9.]+)',text)]
        require(bars and bars[0]==354 and bars[-1]==0 and any(0<v<354 for v in bars),bars)
    if recorder:
        require(recorder.wait(timeout=24)==0,'video capture')
        data=adb('exec-out','cat',video)
        require(data[4:8]==b'ftyp' and b'moov' in data and b'mdat' in data and len(data)>10000,'video container')
        (out/'Rescue.mp4').write_bytes(data)
        text=logs()
    capture('victory')
    result=re.findall(r'GB_RESULT mode=(\w+) stage=1 won=True progress=(\d+) target=(\d+) rating=([123]) award=(\d+) next=True saved=True',text)
    require(len(result)==1 and result[0][0]==mode and int(result[0][1])>=int(result[0][2]) and int(result[0][-1])==(0 if replay else 15),result)
    if mode=='Rescue': require(text.count('GB_RESCUE stage=1 released')==3,'ghost count')
    tap(360,835,5)
    capture('next')
    require(f'GB_BRIEF mode={mode} level=3 opening=True' in logs(),'next stage')
    print(name,result,flush=True)
if __name__=='__main__':
    try:
        vi=False
        for entry in sys.argv[2:]:
            run(Path(sys.argv[1]),entry.split('-')[0],entry.endswith('-repeat'),vi)
            vi=entry.endswith('-repeat')
    finally:
        if shell('getprop','ro.boot.qemu.avd_name')=='GBQA':shell('wm','size','reset')

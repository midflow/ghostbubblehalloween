"""Exclusive SM-G998B only. Start inside first festival boss after confirming the safe area.
Use rendered SurfaceView present intervals, not engine-reported target FPS.
"""
import json,math,re,shlex,statistics,subprocess,sys,threading,time
from pathlib import Path
app='com.midflow.ghostbubble.qa'

def shell(command):
    result=subprocess.run(['adb','-d','shell',command],timeout=12,text=True,stdout=subprocess.PIPE,stderr=subprocess.PIPE)
    if result.returncode:
        raise RuntimeError(f'ADB {result.returncode} {result.stderr[:120]}')
    return result.stdout.strip()

def require(ok,why):
    if not ok:raise RuntimeError(why)

def run(out,center):
    require(shell('getprop ro.product.model')=='SM-G998B' and shell('wm size').endswith('1080x2400'),'Wrong device')
    pid=shell('pidof '+app)
    require(pid.isdigit() and 1160<=center<=1250,'Not ready')
    guard=f'test "$(pidof {app})" = {pid} && dumpsys window |grep mCurrentFocus|grep -Fq "{app}/com.unity3d.player.UnityPlayerActivity" || exit 44; '
    surface=re.search(r'SurfaceView\[com.midflow.ghostbubble.qa/[^ ]+?\(BLAST\)#\d+',shell(guard+'dumpsys SurfaceFlinger --list'))[0]
    stop=threading.Event()
    def active(cmd):
        require(not stop.is_set(),'Monitor stopped')
        return shell(guard+cmd)
    def last(topic):
        return active('logcat -d -b main -v monotonic --pid='+pid+' -s Unity |grep G09_'+topic+' |tail -1')
    def tap(x,y):
        active('input tap %d %d'%(540+round(x*1.35),center-round(y*1.35)))
        time.sleep(.68)
    require('G09_OPEN 6 ' in last('OPEN'),'Start at Boss 6')
    out.mkdir()
    start=time.monotonic()
    def sample():
        try:
            with (out/'frames.jsonl').open('w') as f:
                while not stop.is_set():
                    data=active('dumpsys SurfaceFlinger --latency '+shlex.quote(surface))
                    ts=[int(v.split()[1]) for v in data.splitlines() if len(v.split())==3 and 0<int(v.split()[1])<2**62]
                    print(json.dumps([time.monotonic()-start,ts]),file=f,flush=True)
                    stop.wait(.62)
        finally:
            stop.set()
    monitor=threading.Thread(target=sample)
    monitor.start()
    try:
        for i in range(1,51):
            stage=6 if i<=17 else 12 if i<=34 else 18
            if i in (18,35):
                tap(315,530)
                tap(0,-90)
                time.sleep(1)
                tap(302,403)
                tap(226,-61)
                time.sleep(1)
                require(f'G09_OPEN {stage} ' in last('OPEN'),'Map navigation')
            before=last('RETRY')
            for k in range(4):
                # Vary direct and banked touches and include intentional misses.
                x=(245,592,833,540)[(i+k)%4]
                y=center-145
                try:
                    active(f'input swipe {x} {y} {x} {y} 330')
                except RuntimeError as e:
                    if not str(e).startswith('ADB 255 '): raise
                    # Transport can fail after delivery. Never inject again.
                    print('Transport interrupted, checking receipt',flush=True)
                time.sleep(1.55)
                require(f'G09_SHOT {stage} turn={k+1} ' in last('SHOT'),'Shot drift')
            tap(315,530)
            tap(0,45)
            after=last('RETRY')
            require(before!=after and f'G09_RETRY {stage} turn=0' in after,'Retry drift')
            print(i,after,flush=True)
            for j in range(2):
                report=active('dumpsys meminfo '+pid+' | grep "TOTAL PSS"')
                with (out/'pss.csv').open('a') as f:
                    print(i,stage,j,time.monotonic()-start,int(re.search(r'TOTAL PSS:\s*(\d+)',report)[1]),sep=',',file=f)
                while time.monotonic()-start<(i-.30+j*.30)*24.04:
                    if stop.wait(.25):raise RuntimeError('Lost focus')
        active('true')
        print('DONE',time.monotonic()-start,flush=True)
    finally:
        stop.set()
        monitor.join()

def parse_stream(source,out):
    """Split a single device_soak.sh stream. Never splice interrupted runs."""
    markers=out.with_suffix(out.suffix+'.log')
    require(not markers.exists() and not out.exists(),'Use a new output directory')
    pid=None
    out.mkdir()
    with source.open() as lines, markers.open('x') as log, (out/'frames.jsonl').open('x') as frames, (out/'pss.csv').open('x') as pss:
        done=False
        for line in lines:
            require(not done,'Data after DONE')
            kind,*values=line.split()
            if kind=='FRAME':
                elapsed,*ts=map(int,values)
                print(json.dumps([elapsed/100,ts]),file=frames)
            elif kind=='PSS':
                i,n,k,elapsed,kb=map(int,values)
                require(kb>0,'PSS unavailable')
                print(i,n,k,elapsed/100,kb,sep=',',file=pss)
            elif kind=='RETRY':
                match=re.fullmatch(r'RETRY (\d+)\s+(\d+\.\d+)\s+(\d+)\s+\d+ I Unity\s+: (G09_RETRY \d+ turn=0)',line.rstrip())
                require(match is not None,'Invalid Retry receipt')
                i,t,process,receipt=match.groups()
                require(pid in (None,process),'Process changed')
                pid=process
                print(i,t,receipt,file=log)
            elif kind=='DONE':
                require(len(values)==1,'Invalid end marker')
                print('DONE',int(values[0])/100,file=log)
                done=True
            else:
                raise ValueError('Unexpected record type')

def metrics(out):
    intervals={}
    first=None
    t=-1
    for row in (out/'frames.jsonl').read_text().splitlines():
        sample,frames=json.loads(row)
        require(sample>=t,'Frame clock went backwards')
        t=sample
        # The initial SF history includes frames before monitoring started.
        if not frames:continue
        if first is None:first=frames[-1]
        for a,b in zip(frames,frames[1:]):
            if b>a>=first: intervals[a,b]=(b-a)/1e6
    d=sorted(intervals.values())
    records=(out/'pss.csv').read_text().splitlines()
    pss=[int(row.split(',')[-1])/1024 for row in records]
    require(d and pss and min(pss)>0,'Missing frame or memory samples')
    markers=(out.parent/(out.name+'.log')).read_text()
    retries=re.findall(r'^(\d+)\s+(\d+\.\d+).*G09_RETRY (\d+) turn=0',markers,re.MULTILINE)
    clocks=[float(v) for _,v,_ in retries]
    done=re.findall(r'^DONE (\d+\.?\d*)$',markers,re.MULTILINE)
    expected=[(i,6 if i<=17 else 12 if i<=34 else 18) for i in range(1,51)]
    valid=([(int(i),int(n)) for i,_,n in retries]==expected and
            clocks==sorted(set(clocks)) and t>=1200 and len(done)==1 and float(done[0])>=t and
            [tuple(map(int,line.split(',')[:3])) for line in records]==[(i,n,k) for i,n in expected for k in (0,1)])
    print(json.dumps(dict(complete=valid,retries=len(retries),seconds=t,uniqueIntervals=len(d),observedSeconds=sum(d)/1000,
        fps=1000/statistics.mean(d),p95ms=d[math.ceil(.95*len(d))-1],over50ms=sum(v>50 for v in d),
        maxIntervalMs=max(d),samples=len(pss),medianMiB=statistics.median(pss),peakMiB=max(pss)),indent=2))
    if not valid:sys.exit(1)

if __name__=='__main__':
    if sys.argv[1]=='--exclusive-samsung':run(Path(sys.argv[2]),int(sys.argv[3]))
    elif sys.argv[1]=='--parse':
        parse_stream(Path(sys.argv[2]),Path(sys.argv[3]))
        metrics(Path(sys.argv[3]))
    elif sys.argv[1]=='--metrics':metrics(Path(sys.argv[2]))
    else:sys.exit('Specify --exclusive-samsung, --parse or --metrics')

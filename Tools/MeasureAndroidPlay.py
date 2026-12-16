"""Foreground Unity SurfaceView timing on one USB phone, starting at Rescue selection."""
import argparse,os,re,statistics,subprocess,time
from pathlib import Path

PKG='com.midflow.ghostbubblehalloween'
def shell(*args):
    return subprocess.check_output([os.environ['ANDROID_HOME']+'/platform-tools/adb','-d','shell',*args],
                                   timeout=12,text=True).strip()

def require(condition,message):
    if not condition:
        raise RuntimeError(message)

def foreground():
    require(any(PKG+'/' in line for line in shell('dumpsys','activity','activities').splitlines()
                if 'topResumedActivity' in line or 'mResumedActivity' in line),'game not foreground')

def summarize(times):
    require(len(times)>2,'too few frames')
    ms=[(b-a)/1e6 for a,b in zip(times,times[1:])]
    require(min(ms)>0,'timestamps out of order')
    return (f'frames={len(times)} seconds={sum(ms)/1000:.2f} fps={1000/statistics.mean(ms):.2f} '
            f'p50_ms={statistics.median(ms):.2f} p95_ms={sorted(ms)[int(.95*(len(ms)-1))]:.2f} '
            f'max_ms={max(ms):.2f} over50ms={sum(x>50 for x in ms)}')

def rescue_selected(text):
    taps=re.findall(r'GB_TAP scene=([^\r\n]*)',text)
    return bool(taps and re.match(r'menu label=(Ghost Rescue|Cứu ma)\D*17/30(?:\s|$)',taps[-1])
                and 'GB_BRIEF mode=' not in text)

def compare_runs(first,second):
    def read(path):
        lines=(path/'events.txt').read_text().splitlines()
        shots=[x for x in lines if x.startswith('SHOT ')]
        require(len(shots)==3 and all(s.startswith('SHOT level=62 ') for s in shots)
                and not any(x.startswith('GB_END') for x in lines),'expected Rescue 17 probe')
        frames=list(map(int,(path/'frames-ns.txt').read_text().splitlines()))
        require(frames[-1]-frames[0]>=14_000_000_000,'short capture')
        return shots,summarize(frames)
    a,b=read(first),read(second)
    require(a[0]==b[0],'different shot events')
    print('Three identical shot events including seed, aim, color, cell and board hashes')
    print(a[1])
    print(b[1])

def measure(out,play):
    foreground()
    out.mkdir()
    pid=shell('pidof',PKG)
    require(pid.isdigit(),'single process required')
    def logs():
        text=shell('logcat','-d','--pid='+pid,'-s','Unity:I')
        require(not re.search(r'E Unity|FATAL EXCEPTION',text),'Unity error')
        lines=re.findall(r'Unity\s*:\s*((?:SHOT level=|GB_BRIEF |GB_END |GB_LAUNCH |GB_PRESSURE |GB_PERF )[^\r\n]*)',text)
        (out/'events.txt').write_text('\n'.join(lines)+'\n')
        return lines
    def memory(tag):
        m=shell('dumpsys','meminfo',PKG)
        (out/(tag+'.txt')).write_text('\n'.join(line.strip() for line in m.splitlines()
             if re.match(r'^\s*(TOTAL PSS|Native Heap|Graphics|Code|Java Heap|Private Other):',line))+'\n')
    memory('before')
    if play:
        require(shell('wm','size')=='Physical size: 1220x2712','only calibrated for 1220x2712')
        require(rescue_selected(shell('logcat','-d','--pid='+pid,'-s','Unity:I')),'select Rescue 17 in a fresh process')
        foreground()
        shell('input','tap','610','1555')
        time.sleep(6)
        lines=logs()
        require(any(s.startswith('GB_BRIEF mode=Rescue level=62 ') for s in lines) and not any(s.startswith(('SHOT ','GB_END')) for s in lines),'fresh Rescue only')
    memory('loaded')
    layers=re.findall(r'\{([a-fA-F0-9]+ SurfaceView\['+re.escape(PKG)+r'/[\w.]+\]\(BLAST\)#\d+)',shell('dumpsys','SurfaceFlinger','--list'))
    require(len(layers)==1,'expected one Unity SurfaceView')
    def sample():
        data=shell("dumpsys SurfaceFlinger --latency '"+layers[0]+"'")
        return [int(s.split()[1]) for s in data.splitlines()[1:] if len(s.split())==3 and 0<int(s.split()[1])<2**63-1]
    times=sample()[-1:]
    require(times,'no display timestamps')
    start=time.monotonic()
    turns=0
    while time.monotonic()-start<14:
        if play and turns<3 and time.monotonic()-start>1+4*turns:
            foreground()
            shell('input','swipe','610','1750',str((675,520,700)[turns]),'780','370')
            turns+=1
        time.sleep(.40)
        rows=sample()
        require(times[-1] in rows,'frame ring gap')
        times.extend(x for x in rows if x>times[-1])
    foreground()
    require(shell('pidof',PKG)==pid,'process changed')
    memory('played')
    (out/'frames-ns.txt').write_text('\n'.join(str(x-times[0]) for x in times)+'\n')
    print(summarize(times),flush=True)
    if play:
        events=logs()
        require(sum(x.startswith('SHOT ') for x in events)==3 and not any(x.startswith('GB_END') for x in events),'expected three non-terminal shots')

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('out',type=Path)
    parser.add_argument('--rescue-three-shots',action='store_true')
    parser.add_argument('--compare-with',type=Path)
    args=parser.parse_args()
    if args.compare_with:
        if args.rescue_three_shots:
            parser.error('comparison is offline')
        compare_runs(args.out,args.compare_with)
    else:
        measure(args.out,args.rescue_three_shots)

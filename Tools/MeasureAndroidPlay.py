"""Foreground Unity SurfaceView timing on one USB phone, starting at Rescue selection."""
import argparse,os,re,statistics,subprocess,time
from pathlib import Path
from PlayIntegration.PssPolicy import GAMEPLAY_MIB, within_budget

PKG='com.midflow.ghostbubble'
def shell(*args):
    return subprocess.check_output([os.environ['ANDROID_HOME']+'/platform-tools/adb','-d','shell',*args],
                                   timeout=12,text=True).strip()

def require(condition,message):
    if not condition:
        raise RuntimeError(message)

def foreground(command=None):
    require(any(PKG+'/' in line for line in (command or shell)('dumpsys','activity','activities').splitlines()
                if 'topResumedActivity' in line or 'mResumedActivity' in line),'game not foreground')

def require_overlap(previous, rows, command=None):
    if previous in rows:
        return
    # Never bridge missing presentation timestamps. Diagnose interruptions without
    # storing another application's name or any window content in the evidence.
    foreground(command)
    raise RuntimeError('frame ring gap while game foreground')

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

def window(times):
    require(len(times)>=3 and times[-1]-times[0]>=60_000_000_000,'incomplete minute')
    return summarize(times)

def pss_samples(out):
    samples=[]
    for path in sorted(out.glob('pss-*.txt')):
        m=re.search(r'TOTAL PSS:\s+(\d+)',path.read_text())
        require(m,'missing PSS')
        samples.append(int(m[1]))
    require(samples,'no periodic PSS samples')
    return samples

def pss_report(out):
    samples=pss_samples(out)
    return (f'over_{GAMEPLAY_MIB}={sum(not within_budget(x) for x in samples)} '
            f'pss_samples={len(samples)} median_mib={statistics.median(samples)/1024:.2f} '
            f'peak_mib={max(samples)/1024:.2f} at_or_above_250={sum(x>=250*1024 for x in samples)}')

def measure(out,play,minutes=0,controller=None):
    if controller is not None:
        require(not play and minutes==20, 'controller requires full endurance')
        command=controller.command
    else:
        command=shell
        out.mkdir()
    foreground(command)
    pid=command('pidof',PKG)
    require(pid.isdigit(),'single process required')
    def snapshot():
        text=command('logcat','-d','-v','epoch','--pid='+pid,'-s','Unity:I')
        require(not re.search(r'E Unity|FATAL EXCEPTION',text),'Unity error')
        return [line for line in text.splitlines() if re.search(r'Unity\s*:\s*(SHOT level=|GB_(?:LAUNCH|CENSUS|PERF|END|PRESSURE|BRIEF) )',line)]
    def logs():
        text=command('logcat','-d','--pid='+pid,'-s','Unity:I')
        require(not re.search(r'E Unity|FATAL EXCEPTION',text),'Unity error')
        lines=re.findall(r'Unity\s*:\s*((?:SHOT level=|GB_BRIEF |GB_END |GB_LAUNCH |GB_CENSUS |GB_PRESSURE |GB_PERF )[^\r\n]*)',text)
        (out/'events.txt').write_text('\n'.join(lines)+'\n')
        return lines
    def memory(tag):
        m=command('dumpsys','meminfo',PKG)
        (out/(tag+'.txt')).write_text('\n'.join(line.strip() for line in m.splitlines()
             if re.match(r'^\s*(TOTAL PSS|Native Heap|Graphics|Code|Java Heap|Private Other|GL mtrack|EGL mtrack):',line))+'\n')
    memory('before')
    if play:
        require(command('wm','size')=='Physical size: 1220x2712','only calibrated for 1220x2712')
        require(rescue_selected(command('logcat','-d','--pid='+pid,'-s','Unity:I')),'select Rescue 17 in a fresh process')
        foreground(command)
        command('input','tap','610','1555')
        time.sleep(6)
        lines=logs()
        require(any(s.startswith('GB_BRIEF mode=Rescue level=62 ') for s in lines) and not any(s.startswith(('SHOT ','GB_END')) for s in lines),'fresh Rescue only')
    memory('loaded')
    layers=re.findall(r'\{([a-fA-F0-9]+ SurfaceView\['+re.escape(PKG)+r'/[\w.]+\]\(BLAST\)#\d+)',command('dumpsys','SurfaceFlinger','--list'))
    require(len(layers)==1,'expected one Unity SurfaceView')
    def sample():
        data=command("dumpsys SurfaceFlinger --latency '"+layers[0]+"'")
        return [int(s.split()[1]) for s in data.splitlines()[1:] if len(s.split())==3 and 0<int(s.split()[1])<2**63-1]
    times=sample()[-1:]
    require(times,'no display timestamps')
    start=time.monotonic()
    turns=0
    next_memory=15
    first=0
    completed=0
    last_frame=start
    if minutes:
        logs()
        # Retain a cursor to distinguish new SHOT records from prior play.
        seen=set(snapshot())
        active=0
    while (completed<minutes if minutes else time.monotonic()-start<14):
        if play and turns<3 and time.monotonic()-start>1+4*turns:
            foreground(command)
            command('input','swipe','610','1750',str((675,520,700)[turns]),'780','370')
            turns+=1
        if controller is not None:
            controller.tick(start, completed)
        time.sleep(.40)
        rows=sample()
        require_overlap(times[-1],rows,command)
        previous=times[-1]
        times.extend(x for x in rows if x>times[-1])
        if times[-1]!=previous:
            last_frame=time.monotonic()
        require(time.monotonic()-last_frame<5,'display stalled')
        if minutes and time.monotonic()-start>=next_memory:
            foreground(command)
            require(command('pidof',PKG)==pid,'process changed')
            if controller is not None:
                require(time.monotonic()-start < next_memory+2, 'late memory sample')
                controller.vitals(next_memory)
            memory('pss-%04d'%next_memory)
            next_memory+=15
        if minutes and times[-1]-times[first]>=60_000_000_000:
            # No touch injection during a soak. An idle screen is not gameplay.
            new=[line for line in snapshot() if line not in seen]
            seen.update(new)
            # Preserve per-minute events even when the Android log ring rotates.
            with (out/'timeline.txt').open('a') as f:
                for line in new:
                    print(completed+1,re.split(r'Unity\s*:\s*',line,maxsplit=1)[1],file=f)
            fresh=sum('SHOT level=' in line for line in new)
            completed+=1
            active+=int(fresh>0)
            record=f'minute={completed} shots={fresh} '+window(times[first:])
            print(record,flush=True)
            with (out/'windows.txt').open('a') as f:
                print(record,file=f)
            with (out/'frames-ns.txt').open('a') as f:
                for stamp in times[first+(completed>1):]:
                    print(stamp-times[0],file=f)
            first=len(times)-1
    foreground(command)
    require(command('pidof',PKG)==pid,'process changed')
    if controller is not None:
        controller.finish(start,times)
    memory('played')
    (out/'frames-ns.txt').write_text('\n'.join(str(x-times[0]) for x in times)+'\n')
    print(summarize(times),flush=True)
    if minutes:
        logs()
        print(pss_report(out))
        print(f'minutes_with_shots={active}/{minutes}')
        require(active==minutes,'inactive minutes cannot establish continuous gameplay')
    if play:
        events=logs()
        require(sum(x.startswith('SHOT ') for x in events)==3 and not any(x.startswith('GB_END') for x in events),'expected three non-terminal shots')

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('out',type=Path)
    parser.add_argument('--rescue-three-shots',action='store_true')
    parser.add_argument('--compare-with',type=Path)
    parser.add_argument('--observe-minutes',type=int,choices=range(1,61),metavar='1..60')
    args=parser.parse_args()
    if args.observe_minutes and (args.compare_with or args.rescue_three_shots):
        parser.error('manual observation cannot inject input or compare archives')
    if args.compare_with:
        if args.rescue_three_shots:
            parser.error('comparison is offline')
        compare_runs(args.out,args.compare_with)
    else:
        measure(args.out,args.rescue_three_shots,args.observe_minutes or 0)

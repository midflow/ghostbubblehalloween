"""Observe sample ads on one USB phone. Never inject a tap or record screen content."""
import argparse
import csv
import json
import re
import statistics
import secrets
import time
from pathlib import Path
from MeasureGuestMemory import COLUMNS, PACKAGE, read_memory, shell

GUEST = 'com.midflow.ghostbubble.qa'
MILESTONES = (0, 5, 15, 30, 60)
FIELDS = ['device_ms'] + [key.lower().replace(' ', '_')+'_kib' for key in COLUMNS] + [
    'rss_kib', 'egl_kib', 'gl_kib', 'thermal', 'game_surfaces', 'ad_surfaces', 'activity', 'absolute_swap_kib']
EVENT = re.compile(r'^(\d+\.\d+)\s+.*?\bGB_SAMPLE\s*:\s*'
                   r'((?:owner|sdk|consent|video|interstitial|banner) [a-z ]+)$')


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def incident_counts(text, package, start):
    # Keep event counts only. No stack, device or account identifiers in evidence.
    counts=dict(am_anr=0, am_crash=0, am_proc_died=0, am_kill=0)
    target=re.compile(r'(?<![\w.])'+re.escape(package)+r'(?=[:,\s\]]|$)')
    for line in text.splitlines():
        m=re.match(r'^\s*(\d+\.\d+)\s+.*?\b(am_anr|am_crash|am_proc_died|am_kill)\s*:(.*)',line)
        if m and float(m[1])*1000>=start and target.search(m[3]):
            counts[m[2]]+=1
    return counts


def sample(raw, when, thermal, layers, focus, package=PACKAGE):
    require(package in (PACKAGE,GUEST) and package+'/' in focus, 'game lost focus')
    def optional(pattern):
        m = re.search(pattern, raw)
        return int(m[1]) if m else ''
    owned = [s for s in layers.splitlines() if package+'/' in s and 'SurfaceView' in s]
    absolute = optional(r'TOTAL SWAP \(KB\):\s+(\d+)')
    if absolute != '' and 'TOTAL SWAP PSS:' not in raw:
        counters = read_memory(raw, COLUMNS[:-1]) + ['']
    else:
        counters = read_memory(raw)
    return [when, *counters, optional(r'TOTAL RSS:\s+(\d+)'),
            optional(r'EGL mtrack\s+(\d+)'), optional(r'GL mtrack\s+(\d+)'),
            thermal, len(owned), sum('AdActivity' in s for s in owned),
            'ad' if 'AdActivity' in focus else 'game', absolute]


def review(rows, events, kind):
    require(len(rows) >= 65, 'short trace')
    require(all(r[1]>0 and 0<=r[2]<=r[1] for r in rows),'invalid memory sample')
    require(all(0 < b[0]-a[0] <= 2200 for a,b in zip(rows,rows[1:])), 'missing sample interval')
    tags = {'video':['requested','loaded','shown','earned','dismissed'],
            'interstitial':['requested','loaded','shown','closed'],
            'banner':['requested','loaded','released']}[kind]
    times = [(t, name) for t,name in events if name.startswith(kind+' ')]
    require([name for _,name in times] == [kind+' '+tag for tag in tags], 'incomplete or duplicate lifecycle')
    require(all(a[0]<=b[0] for a,b in zip(times,times[1:])), 'unordered callbacks')
    opening, close = times[0][0], times[-1][0]
    baseline = [r[1] for r in rows if r[0] < opening]
    require(len(baseline)>=3, 'need three pre-load samples')
    base = statistics.median(baseline[-3:])/1024
    showing = [r for r in rows if opening <= r[0] <= close]
    require(showing, 'no sample during ad')
    peak = max(showing, key=lambda r:r[1])
    result = dict(base=base, peak=peak[1]/1024, graphics_at_peak=peak[2]/1024,
                  peak_after_request_s=(peak[0]-opening)/1000)
    # Include load, display, dismissal and the full recovery tail. Subsequent
    # cycles may already have an initialized SDK before the next request.
    after = [r[1] for r in rows if r[0] >= opening]
    result['peak_through_recovery']=max(after)/1024
    for t, tag in times:
        near = min(rows,key=lambda r:abs(r[0]-t))
        require(abs(near[0]-t)<=1200, 'missing callback observation')
        result[tag.replace(' ','_')]=near[1]/1024
    for seconds in MILESTONES:
        target=close+1000*seconds
        point=next((r for r in rows if r[0]>=target), None)
        require(point and point[0]-target<=2200, 'missing recovery interval')
        result['post_'+str(seconds)]=point[1]/1024
    # End-card display is not a callback. Retain the measured tail separately
    # without labelling any screen as a verified end card.
    if kind=='video':
        earned=times[-2][0]
        tail=[r[1] for r in showing if r[0]>=earned]
        result['earned_to_close_samples']=len(tail)
        result['earned_to_close_peak']=max(tail)/1024 if tail else None
    recovery=[r for r in rows if close<=r[0]<=point[0]]
    recovered=max(recovery,key=lambda r:r[1])
    result['recovery_peak']=recovered[1]/1024
    result['recovery_peak_s']=(recovered[0]-close)/1000
    result['recovery_graphics_at_peak']=recovered[2]/1024
    result['delta_60']=result['post_60']-base
    # Filter isolated spikes without hiding them. Preserve raw peaks above.
    late=[r for r in recovery if close+50000<=r[0]]
    result['tail_median']=statistics.median(r[1] for r in late)/1024
    result['graphics_tail_median']=statistics.median(r[2] for r in late)/1024
    result['tail_minus_base']=result['tail_median']-base
    result['peak_to_tail']=result['peak']-result['tail_median']
    return result


def capture(folder, kind, gbqa=False, expected_pid=None, *, guest=False, recovery_emulator=False):
    folder.mkdir()
    require(not recovery_emulator or (guest and not gbqa),'recovery emulator needs isolated Guest')
    target=['-s','emulator-5586'] if recovery_emulator else (['-s','emulator-5582'] if gbqa else ['-d'])
    def run(*args):
        return shell(target, *args)
    if recovery_emulator:
        require(run('getprop','ro.boot.qemu.avd_name')=='GBRecovery','expected GBRecovery emulator')
    if gbqa:
        require(run('getprop','ro.boot.qemu.avd_name')=='GBQA','expected isolated GBQA')
    package=GUEST if guest else PACKAGE
    pid=run('pidof',package)
    require(pid.isdigit(), 'expected one game process')
    require(expected_pid is None or pid==expected_pid, 'process changed between cycles')
    start=int(run('date +%s%3N'))
    end=start+180000
    terminal={'video':'video dismissed','interstitial':'interstitial closed','banner':'banner released'}[kind]
    rows=[]
    events=[]
    thermal=''
    deadline=time.monotonic()+185
    with (folder/'memory.csv').open('x',newline='') as out:
        writer=csv.writer(out)
        writer.writerow(FIELDS)
        while time.monotonic()<deadline:
            tic=time.monotonic()
            when=int(run('date +%s%3N'))
            raw=run('dumpsys','meminfo',pid)
            focus=run('dumpsys window | grep mCurrentFocus')
            # Activity transitions may briefly have no focused window.
            # Never wait through a different app or relax the cadence check.
            for _ in range(4):
                if 'mCurrentFocus=null' not in focus:
                    break
                time.sleep(.1)
                focus=run('dumpsys window | grep mCurrentFocus')
            layers=run('dumpsys SurfaceFlinger --list')
            if len(rows)%10==0:
                status=re.search(r'Thermal Status:\s*(\d+)',run('dumpsys thermalservice'))
                thermal=status[1] if status else ''
            require(run('pidof',package)==pid,'process changed')
            row=sample(raw,when,thermal,layers,focus,package)
            writer.writerow(row)
            rows.append(row)
            out.flush()
            log=run('logcat','-d','-v','epoch','--pid='+pid,'-s','GB_SAMPLE:I')
            current=[(int(round(float(m[1])*1000)),m[2]) for line in log.splitlines()
                     if (m:=EVENT.fullmatch(line.strip())) and float(m[1])*1000>=start]
            if current!=events:
                require(current[:len(events)]==events,'event history lost')
                events=current
                (folder/'events.txt').write_text(''.join(f'{t} {e}\n' for t,e in events))
                for t,e in events:
                    if e==terminal:
                        end=t+60000
                    if e.startswith(kind+' ') and e.endswith(('failed','cancelled','memory')):
                        raise ValueError('ad unavailable')
            if when>=end:
                break
            time.sleep(max(0,1-(time.monotonic()-tic)))
    require(rows[-1][FIELDS.index('activity')]=='game','no return to game')
    stats=review(rows,events,kind)
    raw=run('logcat','-b','events','-d','-v','epoch','-s','am_anr:I','am_crash:I','am_proc_died:I','am_kill:I')
    counts=incident_counts(raw,package,start)
    health=dict(events=counts, same_process=run('pidof',package)==pid,
                target='emulator' if gbqa or recovery_emulator else 'usb', package=package)
    (folder/'health.json').write_text(json.dumps(health,indent=2)+'\n')
    require(health['same_process'] and not any(counts.values()),'process change or Android incident')
    print(' '.join(f'{k}={v:.2f}' if v is not None else f'{k}=unobserved'
                   for k,v in stats.items()),flush=True)
    return pid


def ten(folder, gbqa, guest=False, recovery_emulator=False):
    folder.mkdir()
    session=secrets.token_hex(16)
    pid=None
    for i in range(1,11):
        cycle=folder/f'cycle-{i:02}'
        print(f'Cycle {i}/10: wait for at least three baseline samples before preview',flush=True)
        pid=capture(cycle,'video',gbqa,expected_pid=pid,guest=guest,recovery_emulator=recovery_emulator)
        # No Android process or account identifier leaves memory.
        (cycle/'session.txt').write_text(session+'\n')



if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('kind', choices=['video','banner','interstitial'])
    parser.add_argument('--gbqa',action='store_true')
    parser.add_argument('--guest',action='store_true',help='side-installed .qa package')
    parser.add_argument('--recovery-emulator',action='store_true',help='GBRecovery on 5586, with --guest')
    parser.add_argument('--ten',action='store_true',help='ten manual sample video cycles in one process')
    args=parser.parse_args()
    if args.ten:
        if args.kind!='video':
            parser.error('--ten requires video')
        ten(args.folder,args.gbqa,args.guest,args.recovery_emulator)
    else:
        capture(args.folder,args.kind,args.gbqa,guest=args.guest,recovery_emulator=args.recovery_emulator)

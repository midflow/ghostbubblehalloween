"""Observe sample ads on one USB phone. Never inject a tap or record screen content."""
import argparse
import csv
import re
import statistics
import time
from pathlib import Path
from MeasureGuestMemory import COLUMNS, PACKAGE, read_memory, shell

MILESTONES = (0, 5, 15, 30, 60)
FIELDS = ['device_ms'] + [key.lower().replace(' ', '_')+'_kib' for key in COLUMNS] + [
    'rss_kib', 'egl_kib', 'gl_kib', 'thermal', 'game_surfaces', 'ad_surfaces', 'activity', 'absolute_swap_kib']
EVENT = re.compile(r'^(\d+\.\d+)\s+.*?\bGB_SAMPLE\s*:\s*'
                   r'((?:owner|sdk|consent|video|interstitial|banner) [a-z ]+)$')


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def sample(raw, when, thermal, layers, focus):
    require(PACKAGE+'/' in focus, 'game lost focus')
    def optional(pattern):
        m = re.search(pattern, raw)
        return int(m[1]) if m else ''
    owned = [s for s in layers.splitlines() if PACKAGE in s and 'SurfaceView' in s]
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
    for t, tag in times:
        near = min(rows,key=lambda r:abs(r[0]-t))
        require(abs(near[0]-t)<=1200, 'missing callback observation')
        result[tag.replace(' ','_')]=near[1]/1024
    for seconds in MILESTONES:
        target=close+1000*seconds
        point=next((r for r in rows if r[0]>=target), None)
        require(point and point[0]-target<=2200, 'missing recovery interval')
        result['post_'+str(seconds)]=point[1]/1024
    result['delta_60']=result['post_60']-base
    return result


def capture(folder, kind, gbqa=False):
    folder.mkdir()
    def run(*args):
        return shell(['-s','emulator-5582'] if gbqa else ['-d'], *args)
    if gbqa:
        require(run('getprop','ro.boot.qemu.avd_name')=='GBQA','expected isolated GBQA')
    pid=run('pidof',PACKAGE)
    require(pid.isdigit(), 'expected one game process')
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
            require(run('pidof',PACKAGE)==pid,'process changed')
            row=sample(raw,when,thermal,layers,focus)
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
                    if e.startswith(kind+' ') and e.endswith(('failed','cancelled')):
                        raise ValueError('ad unavailable')
            if when>=end:
                break
            time.sleep(max(0,1-(time.monotonic()-tic)))
    stats=review(rows,events,kind)
    print(' '.join(f'{k}={v:.2f}' for k,v in stats.items()))


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('kind', choices=['video','banner','interstitial'])
    parser.add_argument('--gbqa',action='store_true')
    args=parser.parse_args()
    capture(args.folder,args.kind,args.gbqa)

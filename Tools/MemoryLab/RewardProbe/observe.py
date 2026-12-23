"""Read-only USB sampler for the standalone demo or the side-installed Guest QA."""
import argparse
import csv
from pathlib import Path
import re
import sys
import time

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'PlayIntegration'))
from MeasureGuestMemory import read_memory, shell
from AdRecovery import EVENT

QA = 'com.midflow.ghostbubble.qa'
PROBE = 'com.midflow.ghostbubble.adprobe'
FIELDS = ['TOTAL PSS','Graphics','Java Heap','Native Heap','Private Other','TOTAL RSS','TOTAL SWAP PSS']


def sample(text):
    values = read_memory(text,FIELDS)
    for name in ('EGL','GL'):
        meter = re.findall(r'^\s*'+name+r' mtrack\s+(\d+)',text,re.M)
        if len(meter)!=1:
            raise ValueError('Missing or duplicate graphics counter')
        values.append(int(meter[0]))
    return values


def observe(folder,package):
    def run(*args):
        return shell(['-d'],*args)
    pid=run('pidof',package)
    if not pid.isdigit():
        raise ValueError('Expected one process')
    first=int(run('date +%s%3N'))
    folder.mkdir()
    deadline=time.monotonic()+125
    events=[]
    blanks=0
    with (folder/'memory.csv').open('x',newline='') as out:
        writer=csv.writer(out)
        writer.writerow(['ms','window','unity_surfaces','ad_surfaces']+FIELDS+['EGL','GL'])
        while time.monotonic()<deadline:
            start=time.monotonic()
            when=int(run('date +%s%3N'))
            focus=run('dumpsys window | grep mCurrentFocus')
            if package+'/' in focus:
                state='ad' if 'AdActivity' in focus else 'host'
                blanks=0
            elif 'mCurrentFocus=null' in focus and blanks==0:
                blanks+=1
                state='transition'
            else:
                raise ValueError('Lost foreground')
            raw=run('dumpsys','meminfo',pid)
            layers=run('dumpsys SurfaceFlinger --list').splitlines()
            if run('pidof',package)!=pid:
                raise ValueError('Process changed')
            owned=[s for s in layers if package+'/' in s and 'SurfaceView' in s]
            counts=[sum(x in s for s in owned) for x in ('UnityPlayerActivity','AdActivity')]
            writer.writerow([when,state,*counts,*sample(raw)])
            out.flush()
            log=run('logcat','-d','-v','epoch','--pid='+pid,'-s','GB_SAMPLE:I')
            latest=[(round(float(m[1])*1000),m[2]) for line in log.splitlines()
                    if (m:=EVENT.fullmatch(line.strip())) and float(m[1])*1000>=first]
            if latest[:len(events)]!=events:
                raise ValueError('Lost lifecycle')
            if latest!=events:
                events=latest
                (folder/'events.txt').write_text(''.join(f'{t} {e}\n' for t,e in events))
            closes=[t for t,e in events if e=='video dismissed']
            if closes and when-closes[0]>=30000:
                return
            if any(e in ('video failed','video cancelled') for _,e in events):
                raise ValueError('Incomplete video')
            time.sleep(max(0,.65-(time.monotonic()-start)))
    raise ValueError('Timeout')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder',type=Path)
    parser.add_argument('--guest',action='store_true')
    opts=parser.parse_args()
    observe(opts.folder,QA if opts.guest else PROBE)

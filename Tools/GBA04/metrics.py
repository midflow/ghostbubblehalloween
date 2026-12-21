"""Summarize observed Android counters without imputing missing GPU allocations."""
import csv,math,statistics,sys
from pathlib import Path
root=Path(sys.argv[1])
rows=list(csv.DictReader(root.with_suffix('.csv').open()))
if not rows:raise ValueError('empty')
pss=[int(r['pssKiB'])/1024 for r in rows]
frames=[]
rates=[]
for r in rows:
    p=root/('latency'+r['cycle']+'.txt')
    if not p.exists():continue
    lines=p.read_text().splitlines()
    presented=[int(l.split()[1]) for l in lines[1:] if len(l.split())==3]
    presented=[x for x in presented if 0<x<2**63-1]
    if len(presented)<3:continue
    intervals=[(b-a)/1e6 for a,b in zip(presented,presented[1:]) if b>a]
    if intervals:
        frames.extend(intervals)
        rates.append(1000/statistics.mean(intervals))
def pct(x,q):return sorted(x)[math.ceil(len(x)*q)-1]
print('Android Rescue 1 • 720×1280 • 16 KiB • guest offline')
print('Restart',len(rows),'•',rows[-1]['elapsed'],'s','•',len(rows)*3,'swipe inputs')
print('PSS MiB, first / median / peak / last:',*[round(x,2)for x in (pss[0],statistics.median(pss),max(pss),pss[-1])])
print('First and last ten means (MiB):',round(statistics.mean(pss[:10]),2),round(statistics.mean(pss[-10:]),2))
for key in ('nativeKiB','javaKiB','graphicsKiB'):
    print(key,'max',max(int(r[key]) for r in rows))
if frames:
    print('SurfaceFlinger windows',len(rates),'intervals',len(frames))
    print('P50 / P95 / P99 ms:',*[round(pct(frames,x),2)for x in (.5,.95,.99)])
    print('Window FPS min/median:',round(min(rates),2),round(statistics.median(rates),2))
    print('Intervals >25ms:',sum(t>25 for t in frames))
print('PSS sampled after restart. Frame samples cover recent gameplay only. No device-level GPU inference.')

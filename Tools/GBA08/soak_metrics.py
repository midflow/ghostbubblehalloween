"""Report only consecutive SurfaceFlinger timestamps actually seen within one snapshot."""
import json, sys, statistics, re, math
from pathlib import Path

def metrics(session,log):
    rows=[json.loads(row) for row in session.read_text().splitlines()]
    markers=re.findall(r'^(\d+)\s+(\d+\.\d+)\s+\d+\s+\d+ I Unity\s+: GB_QA_RETRY grid=(-?\d+) mode=Rescue stage=4 sequence=0 score=0 shots=15 flame=\d+ assisted=False',log.read_text(),re.M)
    deltas={}
    pss=[]
    for cycle,action,t,frames,mem in rows:
        if mem:
            pss.append((cycle,action,t,int(re.search(r'TOTAL PSS:\s*(\d+)',mem)[1])/1024))
        for a,b in zip(frames,frames[1:]):
            if b>a:
                deltas[(a,b)]=(b-a)*1e-6
    def stats(ds):
        ds=sorted(ds)
        if not ds:
            return None
        return dict(n=len(ds),sampledSeconds=sum(ds)/1000,averageFps=1000/statistics.mean(ds),
                    p95ms=ds[math.ceil(.95*len(ds))-1],p99ms=ds[math.ceil(.99*len(ds))-1],
                    maxMs=max(ds),over33_34=sum(t>33.34 for t in ds),over50=sum(t>50 for t in ds))
    by_restart=[]
    for _,t,_ in markers:
        by_restart.append(stats(dt for (a,b),dt in deltas.items() if abs(float(t)-b/1e9)<.65))
    values=[v[-1] for v in pss]
    ok=([int(i) for i,t,g in markers]==list(range(1,51)) and rows[-1][2]>=1200 and
        all(by_restart) and len(set(g for i,t,g in markers))==1 and len(set(t for i,t,g in markers))==50 and
        [(c,a) for c,a,t,m in pss]==[(i,j) for i in range(1,51) for j in (0,4)])
    result=dict(complete=ok,restarts=len(markers),duration=rows[-1][2],frames=stats(deltas.values()),
                restartWindows=by_restart,pssSamples=len(values),pssMedianMiB=statistics.median(values),
                pssPeakMiB=max(values),firstTenMedianMiB=statistics.median(values[:10]),
                lastTenMedianMiB=statistics.median(values[-10:]),pss=pss)
    return result

if __name__=='__main__':
    result=metrics(*map(Path,sys.argv[1:3]))
    print(json.dumps(result,indent=2))
    if not result['complete']:
        sys.exit(1)

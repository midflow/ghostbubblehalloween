"""Run on private Guest QA evidence. Never infer Android casts from Editor results."""
from pathlib import Path
import json,re,statistics,sys
from collections import Counter,defaultdict

def require(condition,name):
    if not condition:raise ValueError(name)

def measure(d):
    a=d/'avd'
    def trace(theme):
        lines=(a/(theme+'7.log')).read_text().splitlines()
        require('GB06_BOARD '+theme+' 1729 6A43DE41' in lines,theme)
        return [v for v in lines if v.startswith(('D1_AMMO','GB06_SHOT','GB06_CATCH'))]
    s=trace('original')
    require(s==trace('christmas') and s[-1]=='GB06_SHOT 4 21 51237D0F 6700 Ready 0','shot parity')
    require(sum(v.startswith('GB06_SHOT') for v in s)==4 and s.count('GB06_CATCH 2 1025')==6,'shot count')
    u,v=[json.loads((a/(key+'.json')).read_text()) for key in ('original','christmas')]
    require(len(u['cups'])==len(v['cups'])==5,'cups')
    for l,r in zip(u['cups'],v['cups']):
        require(all(l[k]==r[k] for k in ('pot','world','collider','score','label')),'cup anchor')
    require(all(u[k]==v[k] for k in u if k not in ('theme','shooter','cups')),'board anchors')
    cycles=re.findall(r'^D1_CYCLE (\d+) (\w+)',(a/'cycle.log').read_text(),re.M)
    require(cycles==[(str(i),'original' if i%2 else 'christmas') for i in range(30)],'theme transitions')
    lines=(a/'drops.log').read_text()
    groups=defaultdict(list)
    for lane,item,f,x,y in re.findall(r'G07_DROP lane=(\d) id=(-?\d+) frame=(\d+) dx=([.\d-]+) dy=([.\d-]+)',lines):
        groups[(lane,item)].append((int(f),float(x),float(y)))
    crosses=[]
    for (lane,item),group in groups.items():
        for (f,x,y),(k,u,v) in zip(group,group[1:]):
            if y>=0>v and k==f+1:
                crosses.append(dict(lane=lane,item=item,frameBefore=f,frameAfter=k,dyBefore=y,dyAfter=v,
                                    dx=x+(u-x)*y/(y-v),nearestVerticalPx=min(y,-v)))
    expected=dict(zip('01234',[4,4,6,4,4]))
    require(Counter(z['lane'] for z in crosses)==expected,'crossings')
    require(Counter(re.findall(r'GB06_CATCH (\d) ',lines))==expected,'catch count')
    require(max(abs(z['dx']) for z in crosses)<2,'lateral error')
    (d/'crossings.json').write_text(json.dumps(crosses,indent=2))
    rows=[json.loads(line) for line in (d/'session.jsonl').read_text().splitlines()]
    pss=[int(re.search(r'TOTAL PSS:\s*(\d+)',row[-1])[1])/1024 for row in rows if row[-1]]
    # Deduplicate overlapping SurfaceFlinger windows. Never bridge a sampling gap.
    dt={b:(b-a)/1e6 for row in rows for a,b in zip(row[3],row[3][1:]) if b>a}
    require(all(len(row[3])>1 for row in rows),'empty SurfaceFlinger window')
    log=(d/'soak.log').read_text()
    resets=re.findall(r'^(\d+) .*GB_QA_RETRY grid=-?\d+ mode=Rescue stage=4 sequence=0 score=0 shots=15 flame=\d+ assisted=False',log,re.M)
    result=dict(retries=len(resets),lastSampleSeconds=rows[-1][2],intervals=len(dt),
                fps=1000/statistics.mean(dt.values()),p95ms=statistics.quantiles(dt.values(),n=100)[94],
                above50ms=sum(t>50 for t in dt.values()),pssSamples=len(pss),
                medianMiB=statistics.median(pss),peakMiB=max(pss))
    print(json.dumps(result,indent=2))
    require(resets==list(map(str,range(1,51))) and rows[-1][2]>=1200 and 'DONE' in log,'soak incomplete')
    (d/'metrics.json').write_text(json.dumps(result,indent=2))

if __name__=='__main__':measure(Path(sys.argv[1]))

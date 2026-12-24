"""Summarize the QA 12 device run without counting unsampled frame intervals."""
import csv
import json
import math
import re
import statistics
import sys
from pathlib import Path


def summarize(root):
    records = [json.loads(x) for x in (root/'session.jsonl').read_text().splitlines()]
    # Do not fold the tail of an interrupted cycle into completed-cycle stats.
    end=max(i for i,r in enumerate(records) if r['event']=='checkpoint')
    finished=end+2==len(records) and records[-1]['event']=='finish'
    if not finished:
        records=records[:end+1]
    groups = {'shot': {}, 'retry': {}}
    columns = ['TOTAL PSS','Native Heap','Graphics','Java Heap','Private Other',
               'TOTAL RSS','TOTAL SWAP PSS','Thermal Status','temperature']
    rows = []
    start = records[0]['at']
    last_cycle = 0
    pattern = ['start','ready']
    for r in records:
        event = r['event']
        if event in groups:
            stamps = r['frames']
            if not stamps or stamps != sorted(set(stamps)):
                raise ValueError('invalid frame window')
            for left, right in zip(stamps, stamps[1:]):
                groups[event][right] = (right-left)/1e6
        if event == 'checkpoint':
            last_cycle += 1
            if last_cycle != r['cycle']:
                raise ValueError('cycle gap')
            shots=[x['shot'] for x in records if x.get('cycle')==last_cycle and x['event']=='shot']
            if not 7<=len(shots)<=12 or shots!=list(range(1,len(shots)+1)):
                raise ValueError('shot sequence')
            pattern += ['shot']*len(shots)+['loss','retry','ready','checkpoint']
            sample = [last_cycle, round(r['at']-start,2)]
            for i,key in enumerate(columns):
                match = re.search(key+r':\s*(\d+)',r['metrics'])
                if not match:
                    raise ValueError(key)
                sample.append(round(int(match[1])/(1024 if i<7 else 1 if i==7 else 10),3))
            rows.append(sample)
    if not rows:
        raise ValueError('no completed cycles')
    with (root/'cycles.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n')
        w.writerow(['cycle','device_elapsed_s']+columns)
        w.writerows(rows)
    durations = [round(b['at']-a['at'],3) for a,b in zip(records,records[1:])]
    elapsed = rows[-1][1]
    ok = (finished and elapsed>=1200 and last_cycle>=50 and min(durations)>=0 and max(durations)<10
          and pattern+['finish']==[r['event'] for r in records if r['event']!='transition']
          and all(r.get('error',0)<18 for r in records if r['event']!='transition'))
    summary = dict(complete=ok, seconds=elapsed, cycles=last_cycle, shots=sum(r['event']=='shot' for r in records),
                   longest_event_gap_s=max(durations), metrics={}, frames={})
    for i,k in enumerate(columns):
        values=[r[i+2] for r in rows]
        summary['metrics'][k]=dict(first=values[0],last=values[-1],low=min(values),
                                  median=statistics.median(values),high=max(values),
                                  first10=statistics.median(values[:10]),last10=statistics.median(values[-10:]))
    for key,g in groups.items():
        vals=sorted(g.values())
        def pct(p):
            return round(vals[math.ceil(len(vals)*p)-1],3)
        summary['frames'][key]=dict(intervals=len(vals),seconds=round(sum(vals)/1000,3),
            FPS=round(1000/statistics.mean(vals),2),p50=pct(.5),p95=pct(.95),p99=pct(.99),
            max_ms=pct(1),above50=sum(v>50 for v in vals),above100=sum(v>100 for v in vals))
    (root/'summary.json').write_text(json.dumps(summary,indent=2)+'\n')
    return summary


if __name__=='__main__':
    print(json.dumps(summarize(Path(sys.argv[1])),indent=2))

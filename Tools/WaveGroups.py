"""Matched first-cycle groups for continuous vs limited runs. No player-rate inference."""
import csv,statistics,sys
from pathlib import Path

def summarize(folder):
    with (folder/'waves.csv').open() as f:
        full={(r['seed'],r['wave']):r for r in csv.DictReader(f) if int(r['wave'])<=30}
    with (folder/'study/limited.csv').open() as f:
        trials=list(csv.DictReader(f))
    limited={(r['seed'],r['wave']):r for r in trials}
    expected={(str(seed),str(w)) for seed in (1729,42,2026) for w in range(1,31)}
    if len(trials)!=90 or set(full)!=expected or set(limited)!=expected:
        raise ValueError('missing matched wave/seed pair')
    print('wave,policy,clears,attempts,mean_shots,mean_active_s,total_drops')
    for low,high in ((1,2),(3,5),(6,10),(11,15),(16,20),(21,25),(26,30)):
        for policy,source in [('continuous',full),('limited',limited)]:
            items=[r for (_,wave),r in source.items() if low<=int(wave)<=high]
            print(f'{low}-{high}',policy,sum(r.get('outcome','Win')=='Win' for r in items),len(items),
                  round(statistics.mean(int(r['shots']) for r in items),2),
                  round(statistics.mean(float(r['active_seconds']) for r in items),2),
                  sum(int(r['drops']) for r in items),sep=',')

if __name__=='__main__': summarize(Path(sys.argv[1]))

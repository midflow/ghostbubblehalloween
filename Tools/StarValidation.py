"""Post-fit sample, deliberately disjoint from both calibration cohorts."""
import csv,sys
from pathlib import Path
from StarTrials import run
from CalibrateStars import check,table

def verify(folder):
    targets={i:(a,b,c) for i,a,b,c in (map(int,s.split()) for s in table.read_text().splitlines())}
    with (folder/'verify/results.csv').open() as stream:
        rows=list(csv.DictReader(stream))
    check((folder/'search/results.csv').read_bytes()==(folder/'verify/results.csv').read_bytes(),'validation drift')
    check(len(rows)==24 and {(int(r['id']),int(r['seed'])) for r in rows}=={(i,s) for i in (55,76) for s in seeds},'validation coverage')
    for i in (55,76):
        subset=[r for r in rows if int(r['id'])==i]
        check(all(tuple(int(r[k]) for k in ('first','second','third'))==targets[i] for r in subset),'thresholds')
        wins=[int(r['score']) for r in subset if r['result']=='Win']
        counts=[sum(sum(score>=t for t in targets[i])==j for score in wins) for j in range(4)]
        print(i,len(wins),'wins out of 12, 0/1/2/3',counts)
        check(counts[3]>0,'No post-fit three-star route')

seeds=(73,139,283,569,1151,2309,4621,9257,18517,37039,74093,148201)
if __name__=='__main__':
    folder=Path(sys.argv[1]).resolve()
    folder.mkdir()
    run(folder/'search',2,seeds,subset=[55,76])
    run(folder/'verify',2,seeds,folder/'search',[55,76])
    verify(folder)

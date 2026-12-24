"""Compare unchanged seed-matched original replays, new seals, and policy controls."""
import argparse, csv
from collections import Counter
from pathlib import Path
from statistics import median
from catalog import regular, seals, policies

def read(path):
    with path.open() as f:
        return list(csv.DictReader(f))

def require(ok,reason):
    if not ok:raise ValueError(reason)

def write(path,rows):
    with path.open('w') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n')
        w.writeheader()
        w.writerows(rows)

def main(root,proof,old,traces,controls):
    root.mkdir(exist_ok=True,parents=True)
    certified={int(r['stage']):r for r in read(proof/'proof.csv')}
    require(tuple(certified)==seals,'proof set')
    history=read(old)
    current=read(traces)
    cases={}
    for n in seals:
        cases[n]=read(proof/f'{n}-controls.csv')
    for path in controls:
        for record in read(path):
            n=int(record['stage'])
            require(n in regular and record['policy'] in policies,'control ID')
            cases.setdefault(n,[]).append(dict(policy=record['policy'],seed=record['seed'],
                                                win=str(record['result']=='Win')))
    totals=[]
    comparison=[]
    seeds=[1729,17,97,509,2027,7919]
    for n in range(1,19):
        before=[r for r in history if int(r['stage'])==n]
        require(sorted(int(x['seed']) for x in before)==sorted(seeds),'original seeds')
        after=[r for r in current if int(r['stage'])==n]
        stats=certified.get(n)
        if not stats:
            require(sorted((x['seed'],x['shots'],x['left']) for x in before)==
                    sorted((x['seed'],x['shots'],x['left']) for x in after),'regular parity')
        category='UniqueBoss' if n in seals and n%6==0 else 'UniquePuzzle' if n in seals else (
            'Easy' if n in (1,2,7) else 'Normal' if n in (3,8,13) else 'Hard')
        group=cases[n]
        for name in (*policies,'full','minimum'):
            if not stats and name=='minimum':continue
            sample=[r for r in group if r['policy']==name]
            if not stats and name=='full':
                sample=[dict(seed=r['seed'],win='True') for r in after]
            count=30 if name=='random' and stats else 1
            require(Counter(int(r['seed']) for r in sample)==Counter({k:count for k in seeds}),(n,name))
            totals.append(dict(stage=n,policy=name,wins=sum(x['win']=='True' for x in sample),runs=len(sample)))
        original=[int(x['shots']) for x in before]
        budget={int(x['shots'])+int(x['left']) for x in before}
        require(len(budget)==1,'old budget')
        comparison.append(dict(stage=n,difficulty=category,old_mode=before[0]['mode'],old_budget=budget.pop(),
            old_min=min(original),old_median=median(original),old_max=max(original),
            new_budget=stats['minimum'] if stats else int(after[0]['shots'])+int(after[0]['left']),
            new_median=stats['minimum'] if stats else median(original),
            win_status=stats['status'] if stats else 'SEARCH_INCONCLUSIVE',
            witnesses='1' if stats else '>=1 per seed',required_banks=stats['required_banks'] if stats else '',
            mandatory_swaps=stats['swaps'] if stats else '',verified_seeds=6))
    write(root/'comparison.csv',comparison)
    write(root/'simulation.csv',totals)

if __name__=='__main__':
    p=argparse.ArgumentParser()
    for name in ['root','proof','old','traces']:p.add_argument(name,type=Path)
    p.add_argument('controls',nargs='+',type=Path)
    main(**vars(p.parse_args()))

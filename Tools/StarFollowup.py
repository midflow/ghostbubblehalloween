"""Check the two independent seeds with alternate strategies on flagged levels only."""
import csv,sys
from pathlib import Path
from StarTrials import run
from CalibrateStars import check

def follow(root):
    with Path('docs/STAR_WITNESSES.csv').open() as stream:
        ids=[int(r['id']) for r in csv.DictReader(stream) if '3' not in (r['full1337'],r['full314159'])]
    check(ids,'nothing flagged')
    root.mkdir()
    for p in (0,4):
        for mode in ('search','verify'):
            sample=root/f'search{p}'
            run(root/f'{mode}{p}',p,(1337,314159),sample if mode=='verify' else None,ids)
        check((sample/'results.csv').read_bytes()==(root/f'verify{p}/results.csv').read_bytes(),'followup drift')
    found=set()
    for p in (0,4):
        with (root/f'verify{p}/results.csv').open() as stream:
            for r in csv.DictReader(stream):
                if r['result']=='Win' and int(r['score'])>=int(r['third']): found.add(int(r['id']))
    pending=sorted(set(ids)-found)
    if pending:
        fresh=(17,101,313,4099,65537)
        run(root/'fresh',2,fresh,subset=pending)
        run(root/'repeat',2,fresh,root/'fresh',pending)
        check((root/'fresh/results.csv').read_bytes()==(root/'repeat/results.csv').read_bytes(),'fresh drift')
        with (root/'repeat/results.csv').open() as stream:
            additional={int(r['id']) for r in csv.DictReader(stream)
                        if r['result']=='Win' and int(r['score'])>=int(r['third'])}
        print('Five fresh seeds reached three on',len(additional),'remaining',sorted(set(pending)-additional))
        tail=sorted(set(pending)-additional)
        if tail:
            for policy in (0,4): stress(root,tail,policy)
    print('Alternate strategies reached three on',len(found),'of',len(ids),'remaining',sorted(set(ids)-found))

def stress(root,ids,policy=0):
    # Fixed sample size. Do not stop at the first success or refit on validation.
    seeds=(5,29,61,113,233,467,937,1877,3761,7523)
    sample=root/('stress' if policy==0 else 'alternate')
    replay=root/(sample.name+'Replay')
    run(sample,policy,seeds,subset=ids)
    run(replay,policy,seeds,sample,ids)
    check((sample/'results.csv').read_bytes()==(replay/'results.csv').read_bytes(),'stress drift')
    with (replay/'results.csv').open() as stream:
        rows=list(csv.DictReader(stream))
    for i in ids:
        wins=[r for r in rows if int(r['id'])==i and r['result']=='Win']
        print(i,len(wins),'wins',sum(int(r['score'])>=int(r['third']) for r in wins),'three stars')

if __name__=='__main__': follow(Path(sys.argv[1]).resolve())

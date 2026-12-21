"""Index an exact three-star input sequence per ID and flag weak control coverage."""
from pathlib import Path
import csv,sys
from CalibrateStars import check,read,levels,table

def collect(root,dest):
    target={i:(a,b,c) for i,a,b,c in (map(int,s.split()) for s in table.read_text().splitlines())}
    replay=read(root/'replay',(0,4,8),(1729,42,2026),target)
    hold=read(root/'hold',(2,8),(1337,314159),target)
    rows=[]
    missed=[]
    for i in levels:
        threshold=target[i][2]
        wins=[(shots,p,seed,score) for (level,p,seed),(shots,state,score) in replay.items()
              if level==i and state=='Win' and score>=threshold and p!=8]
        check(wins,i)
        shots,p,seed,score=min(wins)
        log=root/f'replay/p{p}/{seed}-{1+33*((i-1)//33)}.txt'
        route=[s.split()[-1].split(',') for s in log.read_text().splitlines() if s.startswith(f'WIN_STEP level={i} ')]
        check(len(route)==shots and route[-1][-1]=='Win' and
              all(a[7]==b[4] for a,b in zip(route,route[1:])),i)
        def rating(seed):
            _,state,value=hold[i,2,seed]
            return sum(value>=t for t in target[i]) if state=='Win' else 'Lose'
        unseen=[rating(s) for s in (1337,314159)]
        if 3 not in unseen: missed.append(i)
        rows.append([i,threshold,score,seed,p,shots,*unseen,' '.join('/'.join(step[:3]) for step in route)])
    with dest.open('w',newline='') as f:
        writer=csv.writer(f,lineterminator='\n')
        writer.writerow('id third score seed policy shots full1337 full314159 angle_swap_mask'.split())
        writer.writerows(rows)
    print(len(rows),'witnesses. No control full three:',*missed)

if __name__=='__main__':
    collect(Path(sys.argv[1]),Path(sys.argv[2]))

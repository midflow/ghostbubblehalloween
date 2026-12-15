"""Compare matched mode trials. Keep first-policy losses visible in the report."""
import csv,sys
from pathlib import Path
from statistics import mean
from CheckPhysicsReplay import require

def samples(path):
    rows={}
    for policy in (0,1):
        with (path/f'p{policy}/rows.csv').open() as stream:
            for r in csv.DictReader(stream):
                key=r['mode'],int(r['stage']),int(r['seed']),policy
                require(key not in rows and int(r['limited'])==policy,key)
                rows[key]=r
    require(len(rows)==510,'incomplete mode matrix')
    return rows

def compare(before,after,dest):
    old,new=samples(before),samples(after)
    require(old.keys()==new.keys() and all(old[k]['budget']==new[k]['budget'] for k in old),'unpaired mode runs')
    with dest.open('w') as f:
        w=csv.writer(f,lineterminator='\n')
        w.writerow('mode stage budget target par fullWins fullAttempts fullShots fullThree limitedWins limitedAttempts limitedShots limitedThree'.split())
        for mode,count in [('Rescue',30),('Precision',30),('Boss',15),('Endless',30)]:
            for i in range(1,count+1):
                results=[]
                for policy in (0,1):
                    runs=[r for (m,j,seed,p),r in new.items() if m==mode and j==i and p==policy]
                    require(len(runs)==(1 if mode=='Precision' else 3),'sample size')
                    wins=sum(r['result']=='Win' for r in runs)
                    threes=sum(r['rating']=='3' for r in runs)
                    if policy==0: require(wins and (mode=='Endless' or threes),(mode,i))
                    results.extend([wins,len(runs),'/'.join(r['shots'] for r in runs),threes])
                r=runs[0]
                w.writerow([mode,i,r['budget'],r['target'],r['par'] if mode!='Endless' else '',*results])
            for policy in (0,1):
                keys=[k for k in new if k[0]==mode and k[3]==policy]
                def avg(s):return round(mean(int(s[k]['shots']) for k in keys),2)
                print(mode,policy,len(keys),'attempts, mean shots',avg(old),'->',avg(new),
                      'threes',sum(new[k]['rating']=='3' for k in keys),'losses',[k[1:3] for k in keys if new[k]['result']=='Lose'])

if __name__=='__main__': compare(*map(Path,sys.argv[1:]))

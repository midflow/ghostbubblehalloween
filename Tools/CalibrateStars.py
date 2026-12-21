"""Fit thresholds on winning runs only. Validate with frozen routes and unseen seeds."""
import csv,sys
from pathlib import Path
from collections import Counter
import xml.etree.ElementTree as ET

resources=Path('Assets/SweetHalloween/Resources')
table=resources/'CampaignStars.txt'
report=Path('docs/CAMPAIGN_STARS.csv')
levels=range(1,100)

def check(ok,reason):
    if not ok: raise ValueError(reason)

def legacy(i):
    props={p.get('name'):int(p.get('value')) for p in ET.parse(resources/f'Levels/{i}.txt').findall('./properties/property')
           if p.get('name') in ('LMT','STAR1','STAR2','STAR3')}
    return tuple(props[k] for k in ('LMT','STAR1','STAR2','STAR3'))

def read(folder,policies,seeds,targets):
    rows={}
    source={i:legacy(i) for i in levels}
    for p in policies:
        with (folder/f'p{p}/results.csv').open() as stream:
            for r in csv.DictReader(stream):
                i,seed,policy,budget,shots,score,a,b,c=[int(r[k]) for k in 'id seed policy budget shots score first second third'.split()]
                k=i,p,seed
                check(k not in rows and i in levels and seed in seeds and p==policy,k)
                check(budget==source[i][0] and (a,b,c)==targets[i] and 0<shots<=budget and score>=0,k)
                check(r['result']=='Win' or (r['result']=='Lose' and shots==budget),k)
                rows[k]=(shots,r['result'],score)
    check(len(rows)==99*len(policies)*len(seeds),'incomplete matrix')
    return rows

def expanded():
    # The stress cohort had >=30 independent wins each. Preserve the observations
    # separately so re-fitting never reads the final validation cohort.
    scores={}
    seen=set()
    with Path('Tools/Campaign/StarStudy.csv').open() as f:
        for r in csv.DictReader(f):
            i,seed,policy,score=map(int,r.values())
            k=i,seed,policy
            check(k not in seen and seed not in (1729,42,2026) and policy in (0,2,4) and score>0,k)
            seen.add(k)
            scores.setdefault(i,[]).append(score)
    check(set(scores)=={31,55,76,83} and len(seen)==121,'stress coverage')
    return scores

def fit(rows,old):
    new={}
    study=expanded()
    lines=['id,first,old_second,old_third,second,third,full_wins,limited_wins,min_full,median_full,max_full']
    for i in levels:
        full=sorted(score for (level,p,_),(_,result,score) in rows.items() if level==i and p!=8 and result=='Win')
        limited=sum(level==i and p==8 and v[1]=='Win' for (level,p,_),v in rows.items())
        check(full,f'no winning route {i}')
        first=old[i][0]
        # Upper middle order statistic, rounded down to an achievable 50-point step.
        third=full[2*(len(full)-1)//3]//50*50
        cohort=sorted(study.get(i,[]))
        if len(cohort)>=30 and 10*sum(v>=third for v in cohort)<len(cohort):
            third=cohort[2*(len(cohort)-1)//3]//50*50
        if i==1: third=min(third,old[i][2])
        second=third*3//200*50
        check(first<second<third<=max(full),i)
        new[i]=(first,second,third)
        lines.append(','.join(map(str,[i,*old[i],second,third,len(full),limited,full[0],full[len(full)//2],full[-1]])))
    return new,'\n'.join(lines)+'\n'

def distribution(rows,old,new):
    for group in (False,True):
        runs=[(i,v) for (i,p,_),v in rows.items() if (p==8)==group]
        wins=[(i,v[2]) for i,v in runs if v[1]=='Win']
        def ratings(t):
            c=Counter(sum(score>=x for x in t[i]) for i,score in wins)
            return [c[j] for j in range(4)]
        print('limited' if group else 'full',len(wins),'wins of',len(runs),'0/1/2/3 stars',ratings(old),'->',ratings(new),
              'levels with three',len({i for i,s in wins if s>=new[i][2]}))

def run(sample,replay=None,hold=None):
    old={i:legacy(i)[1:] for i in levels}
    train=(0,4,8),(1729,42,2026)
    rows=read(sample,*train,old)
    new,details=fit(rows,old)
    data=''.join(f'{i} {a} {b} {c}\n' for i,(a,b,c) in new.items())
    distribution(rows,old,new)
    if replay is None:
        table.write_text(data)
        report.write_text(details)
        return
    check(table.read_text()==data and report.read_text()==details,'calibration changed')
    check(read(replay,*train,new)==rows,'shots, result or score drift')
    print('frozen',len(rows),'runs',sum(v[0] for v in rows.values()),'shots')
    distribution(read(hold,(2,8),(1337,314159),new),old,new)

if __name__=='__main__':
    check(len(sys.argv) in (2,4),'sample [replay holdout]')
    run(*map(Path,sys.argv[1:]))

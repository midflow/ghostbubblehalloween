"""Check Play Mode terminals and summarize measured active ticks, inventory and budgets."""
from pathlib import Path
import sys,csv,io
from CheckPhysicsReplay import require

def fields(line):
    return dict(item.split('=',1) for item in line.split()[1:] if '=' in item)

def report(root):
    stream=io.StringIO()
    out=csv.writer(stream,lineterminator='\n')
    out.writerow('mode stage policy seed shots left remaining result reason ticks points earns casts combos'.split())
    for mode in ('ClearAll','TimeAttack'):
        for policy in ('full','limited'):
            for seed in (1729,42,2026):
                path=root/policy/f'{mode}-{seed}.txt'
                lines=path.read_text().splitlines()
                events=path.with_suffix('.events').read_text().splitlines()
                ends=[fields(s) for s in events if s.startswith('GB_END ')]
                runs=[fields(s) for s in lines if s.startswith('PRACTICE ')]
                require(len(ends)==len(runs)==20,'missing stage')
                require(not any(s.startswith('CONTACT_DRIFT') for s in lines),'drift')
                require(int(path.with_suffix('.exit').read_text())==int(any(r['result']=='Lose' for r in runs)),'exit')
                for i,(r,end) in enumerate(zip(runs,ends),1):
                    shots=[fields(s) for s in lines if s.startswith(f'SHOT level={i} ')]
                    require(r['stage']==end['stage']==str(i) and r['mode']==end['mode']==mode,'identity')
                    require(len(shots)==int(r['sequence']) and shots[-1]['result']==r['result'],'terminal')
                    require((r['result']=='Win')==(end['reason']=='clear')==(int(r['progress'])==0),'not empty')
                    if policy=='full': require(r['result']=='Win','missing winning proof')
                    casts=[s['cast'] for s in shots if s['cast']!='None+None']
                    if policy=='limited': require(not casts,'unexpected spell')
                    out.writerow([mode,i,policy,seed,len(shots),shots[-1]['left'],r['progress'],r['result'],
                                  end['reason'],end['tick'],end['score'],sum(s['earned']!='None' for s in shots),
                                  len(casts),sum('None' not in cast for cast in casts)])
    return stream.getvalue()

def check_replays(root):
    with Path('Tools/Campaign/PressureInputs.csv').open() as stream:
        rows=list(csv.reader(stream))[1:]
    require(len(rows)==936,'pin count')
    for mode in ('ClearAll','TimeAttack'):
        for seed in (1729,42,2026):
            name=f'{mode}-{seed}'
            pins=[row for row in rows if row[0]==mode and int(row[2])==seed]
            path=root/'replay'/(name+'.txt')
            require(int(path.with_suffix('.exit').read_text())==0,'replay failure')
            actual=[s for s in path.read_text().splitlines() if s.startswith('WIN_STEP ')]
            require(actual==[f"WIN_STEP level={r[1]} turn={r[3]} "+','.join(r[5:]) for r in pins],'route mismatch')
            data=path.with_suffix('.events').read_text()
            require(data==(root/'full'/(name+'.events')).read_text(),'pressure event mismatch')
            require([int(r[4]) for r in pins]==[int(fields(s)['tick']) for s in data.splitlines()
                    if s.startswith('GB_PRESSURE ')],'tick mismatch')
    for policy in ('full','limited'):
        path=root/('paced-'+policy)/'paced.events'
        terminal=[fields(line) for line in path.read_text().splitlines() if line.startswith('GB_END ')]
        require([int(r['stage']) for r in terminal]==list(range(1,21)),'paced coverage')
        require(all(r['reason'] in ('clear','time') for r in terminal),'unexpected terminal')
        require(int(path.with_suffix('.exit').read_text())==int(any(r['reason']=='time' for r in terminal)),'paced exit')


if __name__=='__main__':
    print(report(Path(sys.argv[1])),end='')

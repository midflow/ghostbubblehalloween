"""Audit filtered Play Mode observations. A loss is data only in the constrained policy."""
from pathlib import Path
from collections import Counter
import csv,re,sys
from CheckPhysicsReplay import require

def read(file):
    with file.open() as stream:
        return list(csv.DictReader(stream))

def events(path,seed,policy,ids,verify):
    lines=path.read_text().splitlines()
    require(not any(x.startswith('CONTACT_DRIFT') for x in lines),'unexpected drift')
    runs=[dict(field.split('=') for field in x.split()[1:]) for x in lines if x.startswith('WIN_RUN ')]
    require([int(x['level']) for x in runs]==ids,'missing or reordered run')
    failed=any(x['result']!='Win' for x in runs)
    code=path.with_suffix('.exit').read_text().strip()
    require(code==str(int(failed)) and lines[-1]=='CAMPAIGN_SMOKE result='+code,'gate status')
    from ScoreParity import trace
    points=trace(lines)
    table={}
    for run in runs:
        level=int(run['level'])
        require(run['verify']==str(verify) and int(run['seed'])==seed and
                int(run['strategy'])==(0 if verify else policy),'unexpected run identity')
        steps=[x.split()[-1] for x in lines if x.startswith(f'WIN_STEP level={level} ')]
        shots=[x for x in lines if x.startswith(f'SHOT level={level} seed={seed} ')]
        count,budget=map(int,run['shots'].split('/'))
        require(0<count==len(steps)==len(shots)<=budget,'shot count')
        for i,(row,shot) in enumerate(zip(steps,shots),1):
            values=row.split(',')
            require(len(values)==12 and int(values[10])==budget-i,'shot budget')
            require(f' seq={i} color={values[3]} ' in shot and
                    f'cell={values[5]} before={values[4]} after={values[7]} left={budget-i} result={values[11]} ' in shot,'shot state')
            require(values[11]==('Ready' if i<count else run['result']),'phase')
            if policy==8:
                require(int(values[0])%5==0 and values[1:3]==['0','0'],'restricted input')
        scores=[int(x.split('score=')[1]) for x in lines if x.startswith(f'DRAFT_SCORE level={level} ')]
        require(len(scores)==1,'score count')
        series=[s for s in points if s.startswith(f'SCORE_STEP level={level} ')]
        require(len(series)==count and series[-1].endswith(f' total={scores[0]}'),'final score mismatch')
        table[level]=(steps,scores[0],run['result'],budget,series)
    return table

def check(root):
    with Path('Tools/Campaign/Candidates.tsv').open() as stream:
        drafts={int(r['id']):r for r in csv.DictReader(stream,delimiter='\t')}
    ids=list(range(100,151))
    require(sorted(drafts)==ids,'IDs')
    output=[]
    for directory,seeds,policies in [('full',[1729,42,2026],[0,4]),('limited',[1729,42,2026],[8]),('holdout',[1337,314159],[2])]:
        folder=root/directory
        summaries=read(folder/'balance.csv')
        require(len(summaries)==51*len(seeds)*len(policies),'incomplete summary')
        for seed in seeds:
            for policy in policies:
                key=f'{seed}-{policy}'
                found=events(folder/(key+'-0.txt'),seed,policy,ids,False)
                wins=[i for i in ids if found[i][2]=='Win']
                require(policy==8 or len(wins)==51,'unproven full run')
                replay=events(folder/(key+'-1.txt'),seed,policy,wins,True)
                losses=[i for i in ids if i not in wins]
                if losses:
                    failed=events(folder/f'{seed}-loss.txt',seed,policy,losses,True)
                    require(all(failed[i]==found[i] for i in losses),'loss score drift')
                bands=Counter()
                for level in ids:
                    steps,score,result,budget,series=found[level]
                    spec=drafts[level]
                    require(budget==int(spec['budget']),'changed budget')
                    rows=[r for r in summaries if (int(r['id']),int(r['seed']),int(r['policy']))==(level,seed,policy)]
                    require(len(rows)==1 and rows[0]['result']==result and int(rows[0]['shots'])==len(steps)
                            and int(rows[0]['score'])==score,'summary mismatch')
                    if level not in replay:
                        require(result=='Lose' and len(steps)==budget,'incomplete loss')
                        continue
                    actual,second,phase,limit,repeated=replay[level]
                    require(repeated==series and second==score,f'score drift {level} {seed} {policy}')
                    require(actual==steps and phase=='Win' and limit==budget,'route drift')
                    bands[sum(score>=int(spec['star'+k]) for k in '123')]+=1
                output.append(f'{directory} {key} replayed {len(wins)}/51, paired score bands {sorted(bands.items())}')
    return '\n'.join(output)

if __name__=='__main__':
    print(check(Path(sys.argv[1])))

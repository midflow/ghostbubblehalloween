"""Measure no-inventory runs against the actual candidate XML and replay frozen inputs."""
import csv, re, sys
from pathlib import Path
from CampaignJourney import prepare, inject, require
from VerifyPractice import execute

def run(root, limited=False, holdout=False):
    prepare(root)
    host=root/'host'
    inject(host/'Assets/SweetHalloween/Editor/UnityWinSearch.cs','Debug.Log($"WIN_RUN level=', '''Debug.Log($"DRAFT_SCORE level={id} score={mainscript.Score}");
            Debug.Log($"WIN_RUN level=''')
    if limited:
        driver=host/'Assets/SweetHalloween/Editor/UnityWinSearch.cs'
        # A deliberately constrained solver. No swaps, no specials and a coarser angle grid.
        inject(driver,'action<=4','action<=0')
        inject(driver,'int angle = n-Range;', 'int angle = n-Range; if (angle%5!=0) continue;')
    stages=list(csv.DictReader(open('Tools/Campaign/Candidates.tsv'),delimiter='\t'))
    ids=[int(s['id']) for s in stages]
    require(ids==list(range(100,151)),'draft IDs')
    results=[]
    for seed in ((1337,314159) if holdout else (1729,42,2026)):
        for strategy in ((8,) if limited else (2,) if holdout else (0,4)):
            routes=root/f'{seed}-{strategy}'
            routes.mkdir()
            wins=[]
            expected={}
            for replay in (False,True):
                levels=wins if replay else ids
                log=root/f'{seed}-{strategy}-{int(replay)}.log'
                flags=['-verifyWins','-winFolder',str(routes)] if replay else ['-seekWins','-strategy',str(strategy)]
                rc=execute(host,log,'None',levels,['-campaignNoBoosts',*flags],seed)
                rows=log.read_text(errors='replace').splitlines()
                events=[s for s in rows if s.startswith(('SCORE_STEP ','DRAFT_SCORE ','WIN_RUN ','CONTACT_', 'SHOT level=', 'WIN_STEP ', 'CAMPAIGN_SMOKE result='))]
                log.with_suffix('.txt').write_text('\n'.join(events)+'\n')
                runs=[dict(k.split('=') for k in s.split()[1:]) for s in events if s.startswith('WIN_RUN ')]
                scores=[int(s.split('score=')[1]) for s in events if s.startswith('DRAFT_SCORE ')]
                require([int(r['level']) for r in runs]==levels and len(scores)==len(levels),'missing level')
                if replay:
                    require(rc==0 and events[-1]=='CAMPAIGN_SMOKE result=0','verification failed')
                for r,score in zip(runs,scores):
                    level=int(r['level'])
                    spec=stages[level-100]
                    shots,budget=map(int,r['shots'].split('/'))
                    require(budget==int(spec['budget']) and r['verify']==str(replay),'budget or driver')
                    steps=[s.split()[-1] for s in events if s.startswith(f'WIN_STEP level={level} ')]
                    path=routes/f'{level:03}-{seed}.csv'
                    points=[s for s in events if s.startswith(f'SCORE_STEP level={level} ')]
                    require(len(points)==shots and points[-1].endswith(f' total={score}'),'missing score or late grant')
                    if replay:
                        require(points==expected[level],f'score drift {level} {seed} {strategy}')
                        require(r['result']=='Win' and steps==path.read_text().splitlines(),'changed outcome')
                        continue
                    if r['result']=='Win':
                        expected[level]=points
                        wins.append(level)
                        path.write_text('\n'.join(steps)+'\n')
                    else:
                        require(r['result']=='Lose' and shots==budget,'abnormal loss')
                    results.append([level,seed,strategy,budget,shots,r['result'],score,spec['difficulty']])
            with open(root/'balance.csv','w') as f:
                writer=csv.writer(f,lineterminator='\n')
                writer.writerow('id seed policy budget shots result score difficulty'.split())
                writer.writerows(results)
            print(seed,strategy,len(wins),'verified',flush=True)

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve(),'--limited' in sys.argv,'--holdout' in sys.argv)

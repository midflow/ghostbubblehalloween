"""Discover and independently verify pressure inputs under immutable ammunition.
Do not rewrite or accept the earlier implicit-reroll fixtures as current proofs.
"""
import sys
from pathlib import Path
from ProbePractice import inject, prepare, require
from VerifyPractice import execute

def collect(path,ids,routes):
    seen=set()
    steps=[]
    for line in path.read_text().splitlines():
        if line.startswith('WIN_STEP '): steps.append(line.split()[-1])
        if not line.startswith('PRACTICE '): continue
        fields=dict(v.split('=') for v in line.split()[1:])
        level=int(fields['level'])
        require(level in ids and int(fields['stage'])==level and int(fields['sequence'])==len(steps),line)
        if fields['result']=='Win':
            require(fields['progress']=='0' and steps[-1].endswith(',Win'),line)
            routes[level]=steps
        seen.add(level)
        steps=[]
    require(not steps,'incomplete route')
    return seen

def run(root):
    host=prepare(root)
    inject(host/'Assets/SweetHalloween/Editor/CampaignSmokeCheck.cs',
           'ChallengeRun.Begin(UnityWinSearch.Practice, levelIndex+1);',
           'ChallengeRun.Begin(UnityWinSearch.Practice, Levels[levelIndex]);')
    ids=list(range(1,21))
    results=[]
    for seed in (1729,42,2026):
        for mode in ('TimeAttack','ClearAll'):
            key=f'{mode}-{seed}'
            routes={}
            for strategy in (0,3,6):
                missing=[level for level in ids if level not in routes]
                if not missing: break
                path=root/f'{key}-search{strategy}.log'
                execute(host,path,mode,missing,['-seekWins','-strategy',str(strategy),
                    '-searchAttempts','3','-campaignNoBoosts'],seed)
                require(collect(path.with_suffix('.txt'),ids,routes)==set(missing),'incomplete discovery')
            inputs=root/key
            inputs.mkdir()
            for level,steps in routes.items():
                (inputs/f'{level:03}-{seed}.csv').write_text('\n'.join(steps)+'\n')
            log=root/f'{key}-replay.log'
            require(routes and not execute(host,log,mode,sorted(routes),
                ['-verifyWins','-campaignNoBoosts','-winFolder',str(inputs)],seed),'replay failed')
            actual={}
            collect(log.with_suffix('.txt'),ids,actual)
            require(actual==routes,'replay drift')
            results.append(len(routes))
            print(key,'verified',len(routes),'missing',sorted(set(ids)-set(routes)),flush=True)
    require(sum(results)==120,'not all routes proven')

if __name__=='__main__': run(Path(sys.argv[1]).resolve())

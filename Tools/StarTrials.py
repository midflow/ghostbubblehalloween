"""Original campaign. Sample in isolated Unity copies, retaining losses and frozen inputs."""
from pathlib import Path
import csv,sys
from CampaignJourney import prepare,inject,require
from VerifyPractice import execute
from ScoreParity import trace
import xml.etree.ElementTree as ET

def run(root,policy,seeds,reference=None,subset=None,previous_layout=False):
    require(policy in (0,2,4,8) and len(set(seeds))==len(seeds),'unsupported trial')
    prepare(root)
    host=root/'host'
    driver=host/'Assets/SweetHalloween/Editor/UnityWinSearch.cs'
    if '--legacy' in sys.argv:
        inject(host/'Assets/SweetHalloween/Scripts/Bubbles/creatorBall.cs',
               'checkpoint?.starVersion ?? LevelData.CurrentStarVersion','0')
    if previous_layout or '--legacy' in sys.argv:
        inject(host/'Assets/SweetHalloween/Scripts/Bubbles/creatorBall.cs',
               'checkpoint?.layoutVersion ?? LevelData.CurrentLayoutVersion','0')
    if policy==8:
        inject(driver,'action<=4','action<=0')
        inject(driver,'int angle = n-Range;', 'int angle = n-Range; if (angle%5!=0) continue;')
    inject(driver,'Debug.Log($"WIN_RUN level=', '''Debug.Log($"MEDAL level={id} first={LevelData.star1} second={LevelData.star2} third={LevelData.star3} score={mainscript.Score}");
            Debug.Log($"WIN_RUN level=''')
    results=[]
    for seed in seeds:
        routes=root/str(seed)
        routes.mkdir()
        for start in ([1] if subset else (1,34,67)):
            ids=subset or list(range(start,start+33))
            log=root/f'{seed}-{start}.log'
            args=['-verifyWins','-winFolder',str(reference/str(seed))] if reference else ['-seekWins','-strategy',str(policy)]
            code=execute(host,log,'None',ids,['-campaignNoBoosts',*args],seed)
            raw=log.read_text(errors='replace').splitlines()
            require(not any('Exception:' in s or (reference and s.startswith('WIN_PLAN ')) for s in raw),'unexpected exception or replan')
            lines=[s for s in raw if s.startswith(('MEDAL ','SCORE_STEP ','CONTACT_','SHOT level=','WIN_RUN ','WIN_STEP ','CAMPAIGN_SMOKE result='))]
            log.with_suffix('.txt').write_text('\n'.join(lines)+'\n')
            scores=trace(lines)
            runs=[dict(x.split('=') for x in s.split()[1:]) for s in lines if s.startswith('WIN_RUN ')]
            medals=[dict(x.split('=') for x in s.split()[1:]) for s in lines if s.startswith('MEDAL ')]
            require([int(r['level']) for r in runs]==ids==[int(r['level']) for r in medals] and
                    code==int(any(r['result']=='Lose' for r in runs)) and lines[-1]==f'CAMPAIGN_SMOKE result={code}','incomplete run')
            if reference:
                previous=(reference/log.with_suffix('.txt').name).read_text().splitlines()
                require(trace(previous)==scores,'score drift')
            for run,medal in zip(runs,medals):
                level=int(run['level'])
                shots,budget=map(int,run['shots'].split('/'))
                props={p.get('name'):p.get('value') for p in ET.parse(f'Assets/SweetHalloween/Resources/Levels/{level}.txt').findall('./properties/property')}
                steps=[s.split()[-1] for s in lines if s.startswith(f'WIN_STEP level={level} ')]
                require(len(steps)==shots<=budget==int(props['LMT']) and int(run['seed'])==seed and run['verify']==str(bool(reference)),'budget or seed')
                require(run['result']=='Win' or (run['result']=='Lose' and shots==budget),'unexpected terminal')
                require(f"SCORE_STEP level={level} turn={shots} total={medal['score']}" in scores,'score')
                if policy==8:
                    require(all(x.split(',')[1:3]==['0','0'] and int(x.split(',')[0])%5==0 for x in steps),'limited inputs')
                path=routes/f'{level:03}-{seed}.csv'
                path.write_text('\n'.join(steps)+'\n')
                if reference: require(path.read_bytes()==(reference/str(seed)/path.name).read_bytes(),'changed route')
                results.append([level,seed,policy,budget,shots,run['result'],medal['score'],medal['first'],medal['second'],medal['third']])
            with (root/'results.csv').open('w') as f:
                w=csv.writer(f,lineterminator='\n')
                w.writerow('id seed policy budget shots result score first second third'.split())
                w.writerows(results)
        print(seed,policy,sum(r[1]==seed and r[5]=='Win' for r in results),'wins',flush=True)

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve(),int(sys.argv[2]),list(map(int,sys.argv[3].split(','))),Path(sys.argv[4]).resolve() if len(sys.argv)>4 and sys.argv[4]!="--legacy" else None)

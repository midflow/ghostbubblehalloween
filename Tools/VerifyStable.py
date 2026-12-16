"""Replay immutable-ammo fixtures from Git, without discovery or inventory."""
import csv, sys
from pathlib import Path
from CampaignJourney import prepare as campaign
from ProbePractice import prepare, inject, require
from VerifyPractice import execute

def verify(root,family):
    require(family in ('Campaign','Pressure'),'choose Campaign or Pressure')
    groups={}
    with Path(f'Tools/Campaign/Stable{family}.csv').open() as handle:
        for mode,stage,seed,turn,tick,*step in list(csv.reader(handle))[1:]:
            item=groups.setdefault((mode,int(seed)),{}).setdefault(int(stage),[])
            require(len(item)+1==int(turn) and len(step)==12,'invalid fixture')
            item.append((tick,','.join(step)))
    if family=='Campaign':
        campaign(root)
        host=root/'host'
        require(list(groups)==[('Campaign',1729)],'missing campaign')
    else:
        require(set(groups)=={(mode,seed) for mode in ('TimeAttack','ClearAll') for seed in (42,1729,2026)},'pressure matrix')
        host=prepare(root)
        inject(host/'Assets/SweetHalloween/Editor/CampaignSmokeCheck.cs',
               'ChallengeRun.Begin(UnityWinSearch.Practice, levelIndex+1);',
               'ChallengeRun.Begin(UnityWinSearch.Practice, Levels[levelIndex]);')
    for (mode,seed),levels in groups.items():
        path=root/f'{mode}-{seed}'
        path.mkdir()
        require(sorted(levels)==list(range(1,151 if family=='Campaign' else 21)),'stage coverage')
        for level,steps in levels.items():
            require(steps[-1][1].endswith(',Win'),'unfinished route')
            (path/f'{level:03}-{seed}.csv').write_text(''.join(row+'\n' for _,row in steps))
        for offset in range(0,len(levels),25):
            ids=sorted(levels)[offset:offset+25]
            log=root/f'{mode}-{seed}-{ids[0]}.log'
            rc=execute(host,log,mode if family=='Pressure' else 'None',ids,
                       ['-campaignNoBoosts','-verifyWins','-winFolder',str(path)],seed)
            lines=log.read_text(errors='replace').splitlines()
            require(rc==0 and 'CAMPAIGN_SMOKE result=0' in lines and
                    not any(l.startswith('WIN_PLAN ') or 'Exception:' in l for l in lines),'Unity verification')
            require([s.split()[-1] for s in lines if s.startswith('WIN_STEP ')]==
                    [step for level in ids for _,step in levels[level]],'route drift')
            if family=='Pressure':
                require([s.split('tick=')[1].split()[0] for s in lines if s.startswith('GB_PRESSURE ')]==
                        [tick for level in ids for tick,_ in levels[level]],'timing drift')
if __name__=='__main__': verify(Path(sys.argv[1]).resolve(),sys.argv[2])

"""Play the same catalogue under three seeds. The restricted driver plans no swaps or spells."""
import sys
from pathlib import Path
from ProbePractice import prepare,inject,catalog,require
from VerifyPractice import execute

def run(root,policy,seeds):
    host=prepare(root)
    driver=host/'Assets/SweetHalloween/Editor/UnityWinSearch.cs'
    if policy=='limited':
        inject(driver,'action<=4','action<=0')
        inject(driver,'int angle = n-Range;', 'int angle = n-Range; if (angle%5!=0) continue;')
    elif policy=='wrong':
        inject(driver,'int wall = ChallengeRun.NextWall;', 'int wall = -ChallengeRun.NextWall;')
        inject(driver.parent/'CampaignSmokeCheck.cs','Practice, levelIndex+1);','Practice, (levelIndex+1)*5);')
    elif policy!='full': raise ValueError(policy)
    ids=catalog(host)
    for mode in ('Precision','Rescue','Boss'):
        stages=ids[:15] if mode=='Boss' else ids
        if policy=='wrong':
            if mode!='Precision': continue
            stages=ids[4::5]
        for seed in seeds:
            log=root/f'{mode}-{seed}.log'
            code=execute(host,log,mode,stages,['-seekWins','-campaignNoBoosts'],seed)
            lines=log.read_text(errors='replace').splitlines()
            runs=[s for s in lines if s.startswith('PRACTICE ')]
            losses=[int(s.split('stage=')[1].split()[0]) for s in runs if 'result=Lose' in s]
            print(mode,seed,len(runs),losses,flush=True)
            log.with_suffix('.events').write_text('\n'.join(s for s in lines if s.startswith(('GB_END ','GB_DROP ','GB_TACTIC ','SCORE_STEP ')))+'\n')
            require(len(runs)==len(stages) and not any('Exception:' in s for s in lines) and code==int(bool(losses)),'incomplete')

if __name__=='__main__':run(Path(sys.argv[1]).resolve(),sys.argv[2],list(map(int,sys.argv[3:])))

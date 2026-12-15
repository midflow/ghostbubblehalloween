"""Real Play Mode searches. Retain exhausted runs and reject incomplete or drifting trials."""
import sys
from pathlib import Path
from ProbePractice import prepare, inject, require
from VerifyPractice import execute

def run(root, policy, seeds):
    host = prepare(root)
    if policy=='limited':
        driver=host/'Assets/SweetHalloween/Editor/UnityWinSearch.cs'
        inject(driver,'action<=4','action<=0')
        inject(driver,'int angle = n-Range;', 'int angle = n-Range; if (angle%5!=0) continue;')
    for seed in seeds:
        for mode in ('ClearAll','TimeAttack'):
            path=root/f'{mode}-{seed}.log'
            code=execute(host,path,mode,list(range(1,21)),['-seekWins','-campaignNoBoosts'],seed)
            lines=path.read_text(errors='replace').splitlines()
            runs=[s for s in lines if s.startswith('PRACTICE ')]
            fails=[s for s in runs if 'result=Lose' in s]
            print(mode,len(runs),fails,flush=True)
            require(len(runs)==20 and code==int(bool(fails)) and not any('Exception:' in s for s in lines),'incomplete')
            path.with_suffix('.events').write_text('\n'.join(s for s in lines if s.startswith(('GB_PRESSURE ','GB_RUNE ','GB_DROP ','GB_END ','SCORE_STEP ')))+'\n')

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve(),sys.argv[2],list(map(int,sys.argv[3:])))

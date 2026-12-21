"""Independent first attempts, no swap or spells, 5-degree aiming. Retain all losses."""
import csv,sys
from pathlib import Path
from ProbePractice import prepare,inject,require,catalog
from VerifyPractice import execute

def run(root):
    host=prepare(root)
    base=host/'Assets/SweetHalloween'
    # Report a terminal for each stage instead of automatically entering the next one.
    inject(base/'Scripts/Specials/ChallengeRun.cs','if (won && Mode == ChallengeMode.Endless)',
           'if (won && Mode == ChallengeMode.Endless && !Application.isBatchMode)')
    driver=base/'Editor/UnityWinSearch.cs'
    inject(driver,'action<=4','action<=0')
    inject(driver,'int angle = n-Range;', 'int angle = n-Range; if (angle%5!=0) continue;')
    levels=catalog(host)[:30]
    with (root/'limited.csv').open('w') as f:
        w=csv.writer(f)
        w.writerow(('seed','wave','shots','active_seconds','outcome','reason','drops'))
        for seed in (1729,42,2026):
            log=root/f'wave-{seed}.log'
            rc=execute(host,log,'Endless',levels,['-seekWins','-strategy','8'],seed)
            raw=log.read_text(errors='replace')
            require('Exception:' not in raw and f'CAMPAIGN_SMOKE result={rc}' in raw,'invalid session')
            wins=turns=rows=count=0
            end=None
            for event in raw.splitlines():
                if not event.startswith(('GB_DROP ','GB_END ','PRACTICE ','SHOT level=')): continue
                fields=dict(x.split('=',1) for x in event.split()[1:] if '=' in x)
                if event.startswith('GB_DROP '): rows+=1
                if event.startswith('SHOT '):
                    turns+=1
                    require(int(fields['seq'])==turns and fields['cast']=='None+None','unexpected shot')
                if event.startswith('GB_END '): end=fields
                if event.startswith('PRACTICE '):
                    count+=1
                    won=fields['result']=='Win'
                    require(end and end['stage']==fields['stage']==str(count) and fields['level']==levels[count-1],'order')
                    require(turns==int(fields['sequence']) and turns<=max(8,15-(count-1)//2)+1,'budget')
                    require((won and end['reason']=='clear') or (not won and end['reason'] in ('line','shots')),'reason')
                    w.writerow((seed,count,turns,int(end['tick'])/20,fields['result'],end['reason'],rows))
                    wins+=int(won)
                    turns=rows=0
                    end=None
            require(count==30 and rc==int(wins<30),'incomplete run')
            f.flush()
            print(seed,wins,'of',count,flush=True)

if __name__=='__main__': run(Path(sys.argv[1]).resolve())

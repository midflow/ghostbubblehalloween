"""Sample complete stages including losses. A separate gate exercises real continuous waves."""
import csv,sys
from pathlib import Path
from ProbePractice import prepare,catalog,inject,require
from VerifyPractice import execute

def run(root,limited):
    host=prepare(root)
    base=host/'Assets/SweetHalloween'
    # Stop at the wave boundary in this copy so a loss cannot hide later layouts.
    inject(base/'Scripts/Specials/ChallengeRun.cs','if (won && Mode == ChallengeMode.Endless)','if (won && Mode == ChallengeMode.Endless && !Application.isBatchMode)')
    driver=base/'Editor/UnityWinSearch.cs'
    inject(driver,'Debug.Log($"PRACTICE mode=', 'Debug.Log($"MODE_RATING stage={ChallengeRun.Wave} par={ChallengeRun.Par} rating={ChallengeRun.Rating}"); Debug.Log($"PRACTICE mode=')
    if limited:
        inject(driver,'action<=4','action<=0')
        inject(driver,'int angle = n-Range;', 'int angle = n-Range; if (angle%5!=0) continue;')
    with (root/'rows.csv').open('w') as f:
        writer=csv.writer(f,lineterminator='\n')
        writer.writerow('mode stage seed limited shots budget progress target result par rating'.split())
        for mode in ('Precision','Rescue','Boss','Endless'):
            ids=catalog(host)[:15 if mode=='Boss' else 30]
            for seed in ([1729] if mode=='Precision' else [73,139,283]):
                log=root/f'{mode}-{seed}.log'
                code=execute(host,log,mode,ids,['-seekWins','-strategy','8' if limited else '2'],seed)
                raw=log.read_text(errors='replace')
                require('Exception:' not in raw and f'CAMPAIGN_SMOKE result={code}' in raw,'invalid session')
                rows=[dict(x.split('=') for x in line.split()[1:]) for line in raw.splitlines() if line.startswith('PRACTICE ')]
                require([r['level'] for r in rows]==ids and code==int(any(r['result']=='Lose' for r in rows)),'missing stage')
                awards=[dict(x.split('=') for x in line.split()[1:]) for line in raw.splitlines() if line.startswith('MODE_RATING ')]
                require(len(awards)==len(rows),'rating count')
                for i,r in enumerate(rows,1):
                    shots=int(r['sequence'])
                    budget=12 if mode=='Precision' else max(8,15-(i-1)//2) if mode=='Endless' else 15
                    require(r['mode']==mode and int(r['stage'])==i and 0<shots<=budget and
                            ((r['result']=='Win' and int(r['progress'])>=int(r['target'])) or
                             (r['result']=='Lose' and shots==budget)),r)
                    par=int(awards[i-1]['par'])
                    rating=int(awards[i-1]['rating'])
                    expected=0 if mode=='Endless' or r['result']=='Lose' else 3 if shots<=par else 2 if shots<=par+2 else 1
                    require(int(awards[i-1]['stage'])==i and rating==expected,'wrong rating')
                    writer.writerow([mode,i,seed,int(limited),shots,budget,r['progress'],r['target'],r['result'],par,rating])
                f.flush()
                print(mode,seed,sum(r['result']=='Win' for r in rows),flush=True)
if __name__=='__main__': run(Path(sys.argv[1]).resolve(),bool(int(sys.argv[2])))

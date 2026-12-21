"""Replay exhausted routes unmodified. Preserve Unity's expected non-win exit."""
from pathlib import Path
import sys
from CampaignJourney import prepare,inject,require
from CheckBalance import events
from VerifyPractice import execute

def run(folder,source):
    prepare(folder)
    host=folder/'host'
    inject(host/'Assets/SweetHalloween/Editor/UnityWinSearch.cs','Debug.Log($"WIN_RUN level=', '''Debug.Log($"DRAFT_SCORE level={id} score={mainscript.Score}");
            Debug.Log($"WIN_RUN level=''')
    routes=folder/'frozen'
    routes.mkdir()
    for seed in (1729,42,2026):
        discovery=events(source/f'{seed}-8-0.txt',seed,8,list(range(100,151)),False)
        ids=[level for level,case in discovery.items() if case[2]=='Lose']
        if not ids: continue
        for level in ids:
            (routes/f'{level:03}-{seed}.csv').write_text('\n'.join(discovery[level][0])+'\n')
        log=source/f'{seed}-loss.log'
        rc=execute(host,log,'None',ids,['-campaignNoBoosts','-verifyWins','-winFolder',str(routes)],seed)
        lines=log.read_text(errors='replace').splitlines()
        require(rc==1 and not any('Exception:' in s or s.startswith('WIN_PLAN ') for s in lines),'unexpected failure or replan')
        filtered=[s for s in lines if s.startswith(('SCORE_STEP ','DRAFT_SCORE ','WIN_RUN ','CONTACT_','SHOT level=','WIN_STEP ','CAMPAIGN_SMOKE result='))]
        log.with_suffix('.txt').write_text('\n'.join(filtered)+'\n')
        replay=events(log.with_suffix('.txt'),seed,8,ids,True)
        require(all(replay[i]==discovery[i] for i in ids),'loss drift')
        print(seed,len(ids),'exhausted routes verified',flush=True)

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve(),Path(sys.argv[2]).resolve())

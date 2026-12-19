"""Replay candidate routes at normal time scale with fixed and variable capture steps."""
from pathlib import Path
import sys
from CampaignJourney import prepare,require
from VerifyPractice import execute
from ScoreParity import trace

def run(root,reference):
    prepare(root)
    ids=list(range(100,151))
    expected=trace((reference/'1729-0-1.txt').read_text().splitlines())
    summary=[]
    for cadence in ['30','60','120','variable']:
        args=['-campaignNoBoosts','-verifyWins','-winFolder',str(reference/'1729-0'),
              '-contactFps',cadence if cadence!='variable' else '60']
        if cadence=='variable': args.append('-variableCadence')
        log=root/f'draft-{cadence}.log'
        code=execute(root/'host',log,'None',ids,args)
        rows=[s for s in log.read_text(errors='replace').splitlines()
              if s.startswith(('WIN_STEP ','WIN_RUN ','SHOT level=','SCORE_STEP ','CONTACT_','CAMPAIGN_SMOKE result=','PACING '))]
        log.with_suffix('.txt').write_text('\n'.join(rows)+'\n')
        require(code==0 and rows[-1]=='CAMPAIGN_SMOKE result=0','Unity failed')
        require(trace(rows)==expected,'score mismatch '+cadence)
        for level in ids:
            turns=[s.split()[-1] for s in rows if s.startswith(f'WIN_STEP level={level} ')]
            require(turns==(reference/f'1729-0/{level:03}-1729.csv').read_text().splitlines(),'changed input')
        summary.append(f'{cadence}: 51 wins, {len(expected)} identical scores')
        (root/'summary.txt').write_text('\n'.join(summary)+'\n')
        print(summary[-1],flush=True)

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve(),Path(sys.argv[2]).resolve())

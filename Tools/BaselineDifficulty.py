"""Trial the same constrained policy on original campaign levels for context."""
from pathlib import Path
import csv,re,sys
import xml.etree.ElementTree as ET
from CampaignJourney import prepare, inject, require
from VerifyPractice import execute
from ScoreParity import trace

def run(root):
    prepare(root)
    host=root/'host'
    driver=host/'Assets/SweetHalloween/Editor/UnityWinSearch.cs'
    inject(driver,'action<=4','action<=0')
    inject(driver,'int angle = n-Range;', 'int angle = n-Range; if (angle%5!=0) continue;')
    rows=[]
    for start in (1,34,67):
        ids=list(range(start,start+33))
        log=root/f'run{start}.log'
        code=execute(host,log,'None',ids,['-campaignNoBoosts','-seekWins','-strategy','8'])
        lines=[s for s in log.read_text(errors='replace').splitlines() if s.startswith(('SCORE_STEP ','SHOT level=','WIN_RUN ','WIN_STEP ','CAMPAIGN_SMOKE result='))]
        log.with_suffix('.txt').write_text('\n'.join(lines)+'\n')
        scores=trace(lines)
        runs=[dict(x.split('=') for x in s.split()[1:]) for s in lines if s.startswith('WIN_RUN ')]
        require([int(r['level']) for r in runs]==ids and code==int(any(r['result']=='Lose' for r in runs))
                and lines[-1]==f'CAMPAIGN_SMOKE result={code}','abnormal termination')
        for r in runs:
            i=int(r['level'])
            moves,limit=map(int,r['shots'].split('/'))
            spec={p.get('name'):p.get('value') for p in ET.parse(f'Assets/SweetHalloween/Resources/Levels/{i}.txt').findall('./properties/property')}
            require(limit==int(spec['LMT']),'budget')
            score=int([s for s in scores if s.startswith(f'SCORE_STEP level={i} turn={moves} ')][0].split('total=')[1])
            stars=sum(score>=int(spec[f'STAR{n}']) for n in (1,2,3)) if r['result']=='Win' else 0
            rows.append([i,moves,limit,r['result'],score,stars])
    with (root/'trial.csv').open('w') as out:
        writer=csv.writer(out,lineterminator='\n')
        writer.writerow('id shots budget result score stars'.split())
        writer.writerows(rows)
    print('Baseline policy 8',sum(r[3]=='Win' for r in rows),'wins,',sum(r[-1]==3 for r in rows),'three stars')

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve())

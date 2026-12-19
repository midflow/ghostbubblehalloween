"""Replay the campaign proof set against a disposable host from the current working tree."""
import csv,os,shutil,subprocess,sys
from pathlib import Path
from CampaignJourney import prepare,require
from CheckWins import check_route
import xml.etree.ElementTree as ET

def run(root,inputs):
    prepare(root)
    host=root/'host'
    # Preserve the v1 campaign checkpoint fixture including its original cup routes.
    # New attempts on the nine affected levels run separately in VerifyLegacyVillage.
    from ProbePractice import inject
    inject(host/'Assets/SweetHalloween/Scripts/Bubbles/creatorBall.cs',
           'checkpoint?.layoutVersion ?? 0','checkpoint?.layoutVersion ?? LevelData.CurrentLayoutVersion')
    if '--historical-ammo' in sys.argv:
        from LegacyAmmo import install
        install(host)
    routes=root/'routes'
    routes.mkdir()
    levels=sorted(int(p.stem.split('-')[0]) for p in inputs.glob('???-1729.csv'))
    require(levels==list(range(1,151)),'Expected all 150 routes')
    for path in inputs.glob('???-1729.csv'):
        shutil.copyfile(path,routes/path.name)
    for start in range(0,len(levels),25):
        group=levels[start:start+25]
        key='proof'+str(group[0])
        log=root/(key+'.log')
        with log.with_suffix('.stdout').open('w') as out:
            rc=subprocess.run([os.environ['UNITY_EDITOR'],'-batchmode','-projectPath',str(host),'-buildTarget','Android',
                '-executeMethod','CampaignSmokeCheck.Run','-campaignSeed','1729','-campaignNoBoosts','-auditContacts',
                '-winLevels',','.join(map(str,group)),'-verifyWins','-winFolder',str(routes),
                '-logFile',str(log)],stdout=out,stderr=subprocess.STDOUT).returncode
        log.with_suffix('.exit').write_text(str(rc))
        events=[s for s in log.read_text(errors='replace').splitlines() if s.startswith(('WIN_RUN ','WIN_STEP ','CONTACT_','SHOT level=','CAMPAIGN_SMOKE result='))]
        log.with_suffix('.txt').write_text('\n'.join(events)+'\n')
        print(key,rc,flush=True)
    verify(root)

def verify(root, fixtures=None):
    with open('Tools/Campaign/Candidates.tsv') as stream:
        drafts={int(r['id']):r for r in csv.DictReader(stream,delimiter='\t')}
    summary=['id,shots,seed,result']
    for first in range(1,151,25):
        file=root/f'proof{first}.txt'
        lines=file.with_suffix('.log').read_text(errors='replace').splitlines()
        lines=[s for s in lines if s.startswith(('WIN_', 'CONTACT_', 'SHOT level=', 'CAMPAIGN_SMOKE result='))]
        require(not any(s.startswith('WIN_PLAN ') for s in lines),'unexpected replanning')
        events=iter(s for s in lines if not s.startswith('CONTACT_'))
        require(file.with_suffix('.exit').read_text()=='0' and lines[-1]=='CAMPAIGN_SMOKE result=0',str(file))
        require(not any(s.startswith('CONTACT_DRIFT') for s in lines),'wrong prediction')
        for level in range(first,first+25):
            steps=(root/f'routes/{level:03}-1729.csv').read_text().splitlines()
            if fixtures:
                require(steps==(fixtures/f'{level:03}-1729.csv').read_text().splitlines(),'changed fixture')
            if level<100:
                xml=ET.parse(f'Assets/SweetHalloween/Resources/Levels/{level}.txt')
                props={e.get('name'):e.get('value') for e in xml.findall('./properties/property')}
                budget,mode=int(props['LMT']),int(props['GM'])
            else:
                budget,mode=int(drafts[level]['budget']),int(drafts[level]['mode'])
            trace=list(csv.reader(steps))
            require(0<len(trace)<=budget,'shot count')
            check_route(events,level,trace,trace[0][4],budget,1 if mode else 6)
            plans=[s for s in lines if s.startswith(f'CONTACT_PLAN level={level} ')]
            require(plans==[f'CONTACT_PLAN level={level} turn={n} cell={r[5]} banks={r[6]} mask={r[2]}' for n,r in enumerate(trace,1)],'contact drift')
            summary.append(f'{level},{len(steps)},1729,Win')
        require(list(events)==['CAMPAIGN_SMOKE result=0'],'unexpected events')
        file.write_text('\n'.join(lines)+'\n')
    (root/'results.csv').write_text('\n'.join(summary)+'\n')
    print('Verified all 150 independent Unity wins without inventory boosters.')

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve(),Path(sys.argv[2]))

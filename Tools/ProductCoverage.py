"""Produce per-ID QA coverage. Model outcomes and Unity replays stay separate."""
import csv, re, sys
from pathlib import Path
from CheckPhysicsReplay import require

def generate(root, dest):
    source = root.joinpath('source.txt').read_text().strip()
    require(re.fullmatch('[a-f0-9]{40}',source),'Unclean runtime')
    for gate in ('edit','campaign','play','regress'):
        require((root/(gate+'.exit')).read_text().strip()=='0',gate)
    model = {}
    with Path('Builds/CampaignAudit/audit.csv').open() as stream:
        for row in csv.DictReader(stream):
            if row['layout']=='original': continue
            key = int(row['level'])
            require(row['layout']==('effective' if key<=99 else 'candidate'),'layout')
            model.setdefault(key,{})[row['seed']] = row
    require(len(model)==150,'campaign IDs')
    from VerifyJourney import verify
    verify(root/'journey',Path('Tools/Campaign/JourneyInputs'))
    with (root/'journey/results.csv').open() as f:
        journey={int(row['id']):int(row['shots']) for row in csv.DictReader(f)}
    from VillageStudy import LEVELS
    for level in LEVELS:
        fixture=Path('Tools/Campaign/LegacyVillage')/f'{level:03}-1729.csv'
        journey[level]=len(fixture.read_text().splitlines())
        require(f'WIN_RUN level={level} ' in (root/'original/results.txt').read_text(),'original layout missing')
    result = []
    pinned = (root/'contacts/regression/pinned.log').read_text(errors='replace')
    for level in range(1,151):
        rows = model[level]
        entry = rows['1729']
        proof = re.search(rf'^WIN_RUN level={level} seed=1729 verify=True strategy=0 shots=(\d+)/\d+ result=Win$',pinned,re.M)
        result.append(['Classic' if entry['mode']=='0' else 'Orbit',level,level,entry['limit'],
                       'original-xml' if level in LEVELS else 'baseline' if level<=99 else 'draft',*['' if level in LEVELS else rows[k]['status'] for k in ('1729','42','2026')],
                       'original replay' if level in LEVELS else 'journey+pin' if proof else 'journey','1729',journey[level]])
    directory = root/'practice-probe'
    for mode in ('Rescue','Precision','Boss','Endless'):
        folder = directory/'verification'
        if mode=='Endless':
            text = (root/'endless/Endless.txt').read_text()
            require(text.count('WAVE_ADVANCE ')==60 and 'CAMPAIGN_SMOKE result=0' in text,'missing wave')
            stages = re.findall(r'^CONTACT_CASE level=(\d+) .*?budget=(\d+).*?^SHOT level=\d+ seed=1729 seq=(\d+) [^\n]*result=Win',text,re.M|re.S)
            require(len(stages)==60,'endless results')
            for i,(level,budget,shots) in enumerate(stages[:30],1):
                result.append([mode,i,level,budget,'runtime','','','','live wave',1729,shots])
            continue
        logs = [folder/(mode+'-replay.txt')]
        logs.extend(sorted((directory/'extra-seeds').glob(mode+'-*-replay.txt')))
        proofs = {}
        for path in logs:
            text = path.read_text()
            require('CAMPAIGN_SMOKE result=0' in text and path.with_suffix('.exit').read_text()=='0','failed replay')
            seed = re.search(r'SHOT level=\d+ seed=(\d+)',text)[1]
            for stage,level,shots in re.findall(rf'^PRACTICE mode={mode} stage=(\d+) level=(\d+) sequence=(\d+) .*result=Win',text,re.M):
                proofs.setdefault((stage,level),[]).append((seed,shots))
        for stage,level in re.findall(rf'^PRACTICE mode={mode} stage=(\d+) level=(\d+)',(directory/(mode+'.txt')).read_text(),re.M):
            cases = proofs.get((stage,level),[])
            require(sorted(seed for seed,_ in cases)==['1729','2026','42'],(mode,stage,cases))
            result.append([mode,stage,level,12 if mode=='Precision' else 15,'runtime','','','',
                           'replayed' if cases else 'UNPROVEN','/'.join(k for k,_ in cases),'/'.join(v for _,v in cases)])
    require(len(result)==255 and len({(r[0],r[1]) for r in result})==255,'incomplete catalogue')
    with dest.open('w',newline='') as stream:
        writer = csv.writer(stream,lineterminator='\n')
        writer.writerow(['mode','id','routeId','budget','scope','model1729','model42','model2026','unity','seed','shots','balance','runtime'])
        for row in result:
            review='solver calibrated, player pending' if row[4]=='draft' and (root/'calibration/holdout/balance.csv').exists() else 'player pending'
            if (root/'stars').exists():
                if row[4]=='baseline': review='ratings v1, player pending'
                if row[4]=='draft': review='prior calibration PRODUCT-08, player pending'
            if (root/'mode-study').exists():
                if row[4]=='runtime': review='mode trials, player pending'
                if row[4]=='baseline': review='prior ratings PRODUCT-09, player pending'
                if row[4]=='draft': review='prior calibration PRODUCT-08, player pending'
            if row[4]=='village-v1' and (root/'village').exists():
                review='9 seeds, player pending'
            writer.writerow([*row,review,source[:8]])

if __name__=='__main__':
    generate(Path(sys.argv[1]),Path(sys.argv[2]))

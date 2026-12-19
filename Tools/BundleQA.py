"""Bundle private QA evidence from an isolated Android run. Never export raw logs."""
import datetime
import hashlib
import struct
import json
from pathlib import Path
import re
import subprocess
import sys
import zipfile

root = Path(sys.argv[1])
runtime = (root / 'source.txt').read_text().strip()
if not re.fullmatch('[0-9a-f]{40}', runtime):
    raise ValueError("Dirty or unknown QA source")
head = subprocess.check_output(['git','rev-parse','HEAD'], text=True).strip()
subprocess.run(['git','diff','--exit-code',runtime,head,'--','Assets','Packages','ProjectSettings'],check=True)
clock = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7)))
archive_name = f'GhostBubble_QA_{runtime[:8]}_{clock:%Y%m%d-%H%M}.zip'
entries = {}
def put(path, data, source):
    if isinstance(data, str):
        if any(token in data for token in ['/Users/', '/home/', 'password=', 'Bearer ']):
            raise ValueError(path)
        data = data.encode()
    if path in entries or not data:
        raise ValueError(path)
    entries[path] = (data, source)

def digest(data):
    return hashlib.sha256(data).hexdigest()

apk = (root/'qa.apk').read_bytes()
if digest(apk) != (root/'sha256.txt').read_text().split()[0]:
    raise ValueError('APK differs from build')
local = (root/'local.apk').is_file()
journey = (root/'journey').is_dir()
if journey:
    from VerifyJourney import verify
    for gate in ('journey','device-run','regress','probes','jitter','cadence-run'):
        if (root/(gate+'.exit')).read_text().strip()!='0':
            raise ValueError(gate)
    verify(root/'journey',Path('Tools/Campaign/JourneyInputs'))
    if (root/'original.exit').read_text().strip()!='0': raise ValueError('original village proof')
    put('evidence/original.txt',(root/'original/legacy.txt').read_text(),'fresh original layout replays')
    for path in [*(root/'journey').glob('proof*.txt'),root/'journey/results.csv']:
        put('evidence/journey/'+path.name,path.read_text(),'Unity independent route replay '+runtime)
    discovery = root/'discovery'
    for path in [*discovery.glob('results.csv'),*discovery.glob('seek*.txt')]:
        put('evidence/discovery/'+path.name,path.read_text(),'initial search before Orbit settle fix')
if local:
    for gate in ('offline','offline-audit'):
        if (root/(gate+'.exit')).read_text().strip()!='0':
            raise ValueError(gate)
    put('evidence/development.txt',f'{len(apk)} bytes SHA256 {digest(apk)}','Android development interactions')
    apk=(root/'local.apk').read_bytes()
    device=(root/'local-device.txt').read_text()
    if f'Non-development metadata checked {len(apk)} {digest(apk)}' not in device or 'Success' not in device:
        raise ValueError('Local APK does not match installed binary')
    for path in [root/'offline-audit.txt',root/'local-device.txt',root/'local-check/start.txt']:
        put('evidence/local/'+path.name,path.read_text(),'non-development Android QA')
    for shot in ('menu','settings','resume','after'):
        data=(root/f'local-check/{shot}.png').read_bytes()
        if struct.unpack('>II',data[16:24])!=(720,1600):
            raise ValueError(shot)
        put('screenshots/tall/local/'+shot+'.png',data,'non-development Android upgrade')
    apk_kind='non-development'
else:
    apk_kind='development'
    if journey:
        guard=[s for s in (root/'guard.log').read_text(errors='replace').splitlines()
               if s.startswith('BuildFailedException: Glossy')]
        if not guard or (root/'offline.exit').read_text().strip()!='1':
            raise ValueError('Missing build refusal evidence')
        put('evidence/guard.txt','exit 1\n'+'\n'.join(guard),'internal art protection')
        for gate in ('stripped','stripped-audit','stripped-check'):
            if (root/(gate+'.exit')).read_text().strip()!='0':
                raise ValueError(gate)
        for gate in ('stripped-audit','stripped-check'):
            put('evidence/'+gate+'.txt',(root/(gate+'.txt')).read_text(),'source-only build without external graphics')
for filename in ['handoff.txt', 'campaign.stdout', 'apk_audit.stdout', 'solver.txt']:
    put('evidence/'+filename, (root/filename).read_text(), 'filtered QA outputs')
for case in ('phone','tall','phone-vi','tall-vi'):
    folder = root/case
    if (root/(case+'.exit')).read_text().strip() != '0':
        raise ValueError(case)
    for shot in ['menu','chapter','brief','hud','info','magic','boosters','pause','armed','victory','orbit']:
        data = (folder/(shot+'.png')).read_bytes()
        expected_size = (720,1600 if case.startswith('tall') else 1280)
        if not data.startswith(b'\x89PNG\r\n\x1a\n') or struct.unpack('>II',data[16:24]) != expected_size:
            raise ValueError(shot)
        put('screenshots/'+case.replace('-vi','/vi')+'/'+shot+'.png',data,'Android GBQA API 35 '+case)
    if (folder/'settings.png').exists():
        put('screenshots/'+case.replace('-vi','/vi')+'/settings.png',(folder/'settings.png').read_bytes(),'Android GBQA API 35 '+case)
    logs = (folder/'device.log').read_text(errors='replace').splitlines()
    events = [line[line.index(tag):] for line in logs for tag in ('SCORE_STEP ', 'SHOT level=', 'VILLAGE_VICTORY level=', 'GB_TAP ', 'GB_BRIEF ', 'GB_OUTPUT ', 'GB_OPTIONS ') if tag in line]
    events += [s.strip() for s in (folder/'memory.txt').read_text().splitlines() if 'TOTAL PSS:' in s]
    put('evidence/'+case+'.txt','\n'.join(events),'filtered logcat and dumpsys')
practice = root/'practice'
if (root/'practice.exit').read_text().strip() != '0':
    raise ValueError('Practice capture incomplete')
for mode in ('Rescue','Precision','Boss','Endless'):
    for suffix in ('.png','-after.png','-brief.png'):
        image = practice/(mode+suffix)
        put('screenshots/phone/practice/'+image.name,image.read_bytes(),'GBQA API 35 practice')
    events = [line[line.index('SHOT level='):] for line in (practice/(mode+'.log')).read_text(errors='replace').splitlines()
              if 'SHOT level=' in line]
    if (len(events)<5 if mode=='Endless' else len(events)!=3):
        raise ValueError('Expected 3 practice shots for '+mode)
    if mode=='Endless':
        triggers=[s[s.index('GB_RUNE '):] for s in (practice/'Endless.log').read_text().splitlines() if 'GB_RUNE ' in s]
        if not triggers: raise ValueError('Wave treat not triggered')
        put('evidence/practice/wave-spells.txt','\n'.join(triggers),'Android live Wave Run')
    put('evidence/practice/'+mode+'.txt','\n'.join(events),'filtered Android practice')
if 'product' in sys.argv[2:]:
    result = subprocess.check_output([sys.executable,'-B','Tools/VariableCadence.py',root/'variable','--verify'],text=True)
    put('evidence/variable/check.txt',result,'live Update delta samples and frozen route verification')
    for log in (root/'variable').glob('jitter-*.log'):
        lines = log.read_text(errors='replace').splitlines()
        put('evidence/variable/'+log.stem+'.txt','\n'.join(s for s in lines if s.startswith(('PACING ','CONTACT_', 'WIN_', 'SCORE_STEP ', 'SHOT level=', 'CAMPAIGN_SMOKE result='))),'filtered Editor replay')
    result = subprocess.check_output([sys.executable,'-B','Tools/CheckProduct.py',root],text=True)
    put('evidence/product.txt',result,'Android callback verification')
    for case in ('phone','phone-vi','tall-vi','tall'):
        log = root/'modes'/(case+'.log')
        check = subprocess.check_output([sys.executable,'-B','Tools/CheckProduct.py','--matrix',log],text=True)
        events = [m[1] for line in log.read_text(errors='replace').splitlines()
                  if (m:=re.search(r'Unity *: ((?:GB_(?:TAP|BRIEF|OUTPUT|OPTIONS) |SHOT level=).*)',line))]
        put('evidence/modes/'+case+'.txt',check+'\n'.join(events),'Android mode matrix')
        for mode in ('Precision','Rescue','Boss','Endless'):
            for state in (['stages'] if mode!='Endless' else [])+['start','info','settings','restart','leave']:
                key = f'{case}-{mode}-{state}.png'
                data = (root/'modes'/key).read_bytes()
                if struct.unpack('>II',data[16:24]) != (720,1600 if case.startswith('tall') else 1280):
                    raise ValueError(key)
                put('screenshots/'+case.replace('-vi','/vi')+'/modes/'+mode+'-'+state+'.png',data,'Android mode matrix')
    for directory in ('practice-probe','practice-probe/verification','practice-probe/rescue-seeds','practice-probe/extra-seeds','endless'):
        folder = root/directory
        if not (folder/'summary.txt').is_file():
            raise ValueError(directory)
        for file in [*folder.glob('*.txt'),*folder.glob('*.exit'),*folder.glob('*/*.csv')]:
            put('evidence/'+directory+'/'+str(file.relative_to(folder)),file.read_text(),'Unity challenge probe including failed searches')
    pinned = root/'practice-probe/rainbow/pinned'
    if pinned.with_suffix('.exit').read_text().strip()!='0':
        raise ValueError('Rescue contact replay failed')
    put('evidence/practice-probe/rainbow.txt',pinned.with_suffix('.txt').read_text(),'pinned -48 degree replay')
    if (root/'funded/help.exit').read_text().strip()!='0':
        raise ValueError('Help fixture failed')
    put('evidence/help.txt',(root/'funded/help.txt').read_text(),'controlled Editor UI callbacks')
    put('evidence/coverage.csv',Path('docs/PRODUCT_COVERAGE.csv').read_text(),'ProductCoverage.py')
    put('evidence/campaign-model.csv',Path('Builds/CampaignAudit/audit.csv').read_text(),'CampaignAudit, approximate model')
    path = root/'interactions'
    for name in ('orbit-brief','orbit-progress','album','locked','companion','selection','muted','persisted','back','paused-settings','home','restored','continued'):
        image = (path/(name+'.png')).read_bytes()
        if image[:8] != b'\x89PNG\r\n\x1a\n' or struct.unpack('>II',image[16:24]) != (720,1280):
            raise ValueError(name)
        put('screenshots/phone/interactions/'+name+'.png',image,'GBQA Android input')
    for name in ('orbit','toggles','cold','home','resume'):
        lines = (path/(name+'.log')).read_text(errors='replace').splitlines()
        rows = [m[1] for line in lines if (m:=re.search(r'Unity *: ((?:GB_(?:TAP|BRIEF|OUTPUT|HOME|OPTIONS) |SHOT level=).*)',line))]
        put('evidence/interactions/'+name+'.txt','\n'.join(rows),'filtered Android events')
    put('evidence/interactions/check.txt',(root/'interactions-check.txt').read_text(),'ProductInteractions.sh')
checks = []
for gate in ['source','assets','manifest','packages','edit','play','campaign','android','apk_audit']:
    status = (root/(gate+'.exit')).read_text().strip()
    if status != '0':
        raise ValueError(gate)
    checks.append(gate+' exit '+status)
for log in ['edit.log','play.log','campaign.stdout','solver.txt']:
    checks.extend(s for s in (root/log).read_text(errors='replace').splitlines()
                  if re.match(r'^(RESUME_CHECK|CORE_CHECKS|PROGRAM_CHECKS|SPECIAL_CHECKS|PROGRESS_CHECKS|CAMPAIGN_SMOKE|Validated |Campaign solver audit|VILLAGE_ART)',s))
put('evidence/gates.txt','\n'.join(checks),'Run-QA.sh')
for key in sys.argv[2:]:
    if key in ('contacts','cadence','product'):
        continue
    if not re.fullmatch('[a-zA-Z0-9]+',key):
        raise ValueError(key)
    src = Path('Builds/Program')/key
    lines = src.with_suffix('.log').read_text(errors='replace').splitlines()
    put('evidence/'+key+'.txt','exit '+src.with_suffix('.exit').read_text()+'\n'.join(
        line for line in lines if line.startswith(('InvalidDataException: Expected ', 'WIN_', 'TRACE_', 'UNITY_PARITY ', 'UNITY_CAST ', 'SHOT level=', 'PROBE ', 'FORECAST '))), 'Unity Play Mode '+key)
for level in (32,38,48,53,33,37,41):
    path = Path('Builds/CampaignAudit')/f'{level:03}-effective-1729.csv'
    put('evidence/replay/model/'+path.name,path.read_bytes(),'CampaignAudit approximate geometry')
    pinned = Path('Tools/Campaign/ReplayInputs')/path.name
    prediction = Path('Builds/PhysicsReplay')/path.name
    if 'forecast' in sys.argv[2:]:
        put('evidence/replay/pinned/'+path.name,pinned.read_bytes(),'v0.4 inputs (angle and swap)')
        put('evidence/replay/physics/'+path.name,prediction.read_bytes(),'Unity probe + independent CampaignSolver')
if 'forecast' in sys.argv[2:]:
    output = subprocess.check_output([sys.executable, 'Tools/CheckPhysicsReplay.py',
        'Builds/Program/forecast.log', 'Builds/Program/verify.log'],text=True)
    put('evidence/replay/check.txt',output,'revalidated during packaging')
for key in sys.argv[2:]:
    if not re.fullmatch(r'casts[0-9]*',key):
        continue
    output = subprocess.check_output([sys.executable, '-B', 'Tools/CheckCasts.py',
        'Builds/Program/'+key+'.log'],text=True)
    put('evidence/'+key+'-check.txt',output,'revalidated during packaging')
if 'wins' in sys.argv[2:]:
    for key in ('winsA','wins'):
        if key in sys.argv[2:] and 'discovery' in sys.argv[2:]:
            result = subprocess.check_output([sys.executable, '-B', 'Tools/CheckDiscovery.py',
                'Builds/Program/discovery.log', 'Builds/Program/'+key+'.log'],text=True)
            put('evidence/wins/'+key+'-discovery.txt',result,'revalidated during packaging')
    device = subprocess.check_output([sys.executable, '-B', 'Tools/TestDeviceSession.py', str(root)],text=True)
    put('evidence/android-session.txt',device,'revalidated during packaging')
    output = subprocess.check_output([sys.executable, '-B', 'Tools/TestWins.py'],text=True)
    put('evidence/wins/check.txt',output,'revalidated during packaging')
    for path in sorted(Path('Tools/Campaign/UnityWins').glob('*-1729.csv')):
        put('evidence/wins/'+path.name,path.read_bytes(),'Unity winning inputs at '+head)
if 'cadence' in sys.argv[2:]:
    folder = root/'cadence'
    output = subprocess.check_output([sys.executable,'-B','Tools/TestCadence.py',folder], text=True)
    put('evidence/cadence/results.txt',output,'frozen route checks at packaging')
    inputs = sorted(Path('Tools/Campaign/CadenceInputs').glob('*.csv'))
    frozen = ''.join(digest(path.read_bytes())+'  '+path.as_posix()+'\n' for path in inputs)
    if len(inputs) != 6 or frozen != (folder/'inputs.sha256').read_text():
        raise ValueError('Changed cadence inputs')
    put('evidence/cadence/inputs.sha256',frozen,'fixture paths relative to repository root')
    for path in inputs:
        put('evidence/cadence/inputs/'+path.name,path.read_bytes(),'frozen 30 Hz route at '+head)
    for seed in (1729,42,2026):
        for fps in (30,60,120):
            src = folder/f's{seed}f{fps}.log'
            events = [line for line in src.read_text(errors='replace').splitlines()
                      if line.startswith(('CONTACT_', 'WIN_', 'SCORE_STEP ', 'SHOT level=', 'CAMPAIGN_SMOKE result='))]
            put('evidence/cadence/'+src.stem+'.txt','exit '+src.with_suffix('.exit').read_text()+
                '\n'.join(events),'filtered fixed-input replay '+runtime)
    baseline = folder/'before'
    if baseline.exists():
        if (baseline/'inputs.sha256').read_text() != frozen:
            raise ValueError('Different pre-fix and post-fix cadence inputs')
        ref = (baseline/'source.txt').read_text().strip()
        if not re.fullmatch('[0-9a-f]{40}',ref):
            raise ValueError('Unknown pre-fix revision')
        for src in sorted(baseline.glob('s*f*.log')):
            events = [line for line in src.read_text(errors='replace').splitlines()
                      if line.startswith(('WIN_AIM ', 'WIN_STEP ', 'WIN_RUN ', 'InvalidDataException: Expected '))]
            put('evidence/cadence/before/'+src.stem+'.txt','exit '+src.with_suffix('.exit').read_text()+
                '\n'.join(events),'pre-fix replay '+ref)
if 'contacts' in sys.argv[2:]:
    # Re-run all evidence checks against raw logs. Never copy raw Editor output.
    folder = root/'contacts'
    regression = folder/'regression'
    matrix = folder/'matrix'
    commands = [
        ['Tools/CheckContacts.py', '--pinned', regression/'pinned.log'],
        ['Tools/TestContacts.py', regression/'pinned.log', matrix/'s2026f30.log'],
        ['Tools/CheckContacts.py', regression/'search.log', regression/'playback.log'],
        ['Tools/CheckContacts.py', '--replay', matrix],
    ]
    summary = ''.join(subprocess.check_output([sys.executable,'-B',*args],text=True) for args in commands)
    put('evidence/contacts/results.txt',summary,'revalidated during packaging')
    for src in sorted(folder.rglob('*.log')):
        lines = src.read_text(errors='replace').splitlines()
        events = [line for line in lines if line.startswith(('CONTACT_', 'WIN_', 'SCORE_STEP ', 'SHOT level=', 'CAMPAIGN_SMOKE result='))]
        code = src.with_suffix('.exit').read_text().strip()
        if code != '0' or not events:
            raise ValueError(src)
        name = src.relative_to(folder).with_suffix('.txt').as_posix()
        put('evidence/contacts/'+name,'exit '+code+'\n'+'\n'.join(events),'filtered Unity Play Mode '+runtime)
        if src.parent.name == 'playback' or src.name == 'playback.log':
            traces = {}
            for line in events:
                if line.startswith('WIN_STEP '):
                    _,level,turn,row = line.split()
                    traces.setdefault(level.split('=')[1],[]).append(row)
            for level, rows in traces.items():
                put('evidence/contacts/routes/'+src.stem+'-'+level+'.csv','\n'.join(rows)+'\n','verified '+name)
put('external_assets/INPUT.txt','GhostBubble_Consolidated_Handoff_v0.4.zip\n79a0eab27f53d1ee0027615613dcae084ec94ddf6184a0b281e275ca9ddf6615\nNo modified external assets. See Tools/InstallArt.py.','Owner handoff')
apk_name=archive_name[:-4]+'.apk'
external=dict(path=apk_name,bytes=len(apk),sha256=digest(apk),source=runtime)
if (root/'pressure').is_dir():
    from PressureReport import report,check_replays
    check_replays(root/'pressure')
    summary=report(root/'pressure')
    if summary!=Path('docs/PRESSURE_TRIALS.csv').read_text(): raise ValueError('Pressure results changed')
    put('evidence/pressure/results.csv',summary,'checked Play Mode trials')
    for file in [*(root/'pressure').glob('*.txt'),*(root/'pressure').glob('*/*')]:
        if file.is_file() and file.suffix in ('.txt','.events','.exit'):
            put('evidence/'+file.relative_to(root).as_posix(),file.read_text(),'filtered Play Mode evidence')
if (root/'pressure').is_dir() or (root/'tactics').is_dir():
    device=root/'pressure-device'
    for case,reason in [('Boss-win','clear'),('ClearAll-win','clear'),('ClearAll-loss','shots'),
                        ('TimeAttack-loss','time'),('TimeAttack-win','clear'),('Survival-loss','line')]:
        events=(device/(case+'.txt')).read_text()
        if 'reason='+reason+' ' not in events or 'saved=True' not in events: raise ValueError(case)
        if case=='Boss-win' and 'cast=Pumpkin+Rainbow' not in events: raise ValueError('combo')
        if case=='Survival-loss' and events.count('GB_DROP ')<2: raise ValueError('feed')
        movie=(device/(case+'.mp4')).read_bytes()
        if movie[4:8]!=b'ftyp' or b'moov' not in movie or b'mdat' not in movie: raise ValueError(case)
    resume='\n'.join(f.read_text() for f in device.glob('Resume-*.txt'))
    feed=re.search(r'GB_DROP tick=(\d+) rows=2 .*hash=(\w+)',resume)
    restored=re.search(r'GB_PRESSURE mode=Survival seq=2 tick=(\d+) rows=2',resume)
    if not feed or not restored or not (0<=int(restored[1])-int(feed[1])<180) or 'before='+feed[2] not in resume:
        raise ValueError('Survival restore')
    for file in device.iterdir():
        if file.suffix=='.mp4':
            put('videos/'+file.name,file.read_bytes(),'GBQA screenrecord without audio')
        elif file.suffix=='.txt':
            put('evidence/android/'+file.name,file.read_text(),'GBQA filtered gameplay')
        elif file.suffix=='.png' and (not file.stem.endswith(('-menu','-brief')) or file.name in ('Boss-win-menu.png','Resume-menu.png')):
            put('screenshots/phone/pressure/'+file.name,file.read_bytes(),'GBQA pressure modes')
    for file in (root/'initial12').glob('*.filtered'):
        put('evidence/failures/'+file.name,file.read_text(),'initial failure')
    for file in (root/'touch').glob('*.txt'):
        put('evidence/touch/'+file.name,file.read_text(),'PRODUCT-12 portrait inputs reused for Android replay')
if (root/'tactics').is_dir():
    for log in (root/'tactical-diagnostics').glob('*.txt'):
        put('evidence/failures/'+log.name,log.read_text(),'filtered development diagnostics before final acceptance')
    from OpeningStudy import analyze
    analyze(root/'openings')
    for f in ('results.csv','routes.txt','routes.exit'):
        put('evidence/openings/'+f,(root/'openings'/f).read_text(),'Precision 20 paired openings including losses')
    from TacticalReport import report as tactical
    folder=root/'tactics'
    rows=tactical(folder)
    if rows!=Path('docs/TACTICAL_TRIALS.csv').read_text():
        raise ValueError('Tactical results changed')
    put('evidence/tactics/results.csv',rows,'Unity first attempts and intentional wrong walls')
    for f in sorted(folder.glob('*/*')):
        if f.is_file() and f.suffix in ('.txt','.events','.exit'):
            put('evidence/tactics/'+f.relative_to(folder).as_posix(),f.read_text(),'filtered tactical trials')
    if (root/'pressure-repeat.exit').read_text().strip()!='0':
        raise ValueError('pressure mismatch')
    put('evidence/pins/replay.txt',(root/'pressure-repeat.txt').read_text(),'PRODUCT-12 frozen inputs against current runtime')
    for f in (root/'pins/replay').glob('*'):
        if f.is_file() and f.suffix in ('.txt','.events','.exit'):
            put('evidence/pins/'+f.name,f.read_text(),'pressure replay')
    cups=sorted(s for log in (root/'journey').glob('proof*.log')
                for s in log.read_text(errors='replace').splitlines() if s.startswith('GB_CUP '))
    if sorted(int(s.split()[1].split('=')[1]) for s in cups)!=list(range(5,100,5)) or any('earned=True' not in s for s in cups):
        raise ValueError('Unproven campaign cup')
    put('evidence/cups.txt','\n'.join(cups)+'\n','campaign proof replays')
    text=(root/'bank-touch/device.txt').read_text()
    if 'reason=bank' not in text or 'GB_RESULT mode=Precision stage=5 won=True' not in text:
        raise ValueError('missing bank retry')
    put('evidence/bank-touch.txt',text,'Android loss, retry and win')
if (root/'initial/practice/Rescue-brief.png').exists():
    failed = root/'initial'
    put('evidence/initial/practice.exit',(failed/'practice.exit').read_text(),'Android first attempt')
    put('evidence/initial/Rescue-loading.png',(failed/'practice/Rescue-brief.png').read_bytes(),'premature capture')
    events = [line.split('GB_',1)[1] for line in (failed/'practice/Rescue.log').read_text().splitlines()
              if 'GB_BRIEF ' in line or 'GB_TAP ' in line]
    put('evidence/initial/Rescue.txt',''.join('GB_'+s+'\n' for s in events),'filtered events before harness fix')
if (root/'village').is_dir():
    from CheckVillage import check
    village = root/'village'
    put('evidence/village/summary.csv',check(village),'paired Play Mode trials')
    for file in sorted(village.rglob('*')):
        if file.is_file() and file.suffix in ('.exit','.txt','.csv') and 'host' not in file.parts:
            put('evidence/village/'+file.relative_to(village).as_posix(),file.read_text(),'filtered village trials')
if (root/'mode-study').exists():
    from ScoreParity import compare
    folder=root/'mode-study'
    calculated=subprocess.check_output([sys.executable,'-B','Tools/ModeBalance.py',folder/'before',folder/'after',folder/'balance.csv'],text=True)
    if (folder/'balance.csv').read_bytes()!=Path('docs/MODE_BALANCE.csv').read_bytes():
        raise ValueError('Mode report changed')
    put('evidence/mode-study/results.txt',calculated,'historical PRODUCT-10 paired Unity trials')
    put('evidence/mode-study/parity.txt',compare(root),'turn-by-turn replay')
    for f in folder.rglob('*'):
        if f.is_file() and f.suffix in ('.txt','.csv','.exit'):
            put('evidence/mode-study/'+f.relative_to(folder).as_posix(),f.read_text(),'historical PRODUCT-10 mode study')
    for key in ('Rescue','Rescue-repeat','Precision','Boss'):
        text=(root/'mode-wins'/(key+'.txt')).read_text()
        if text.count('GB_RESULT ')!=1 or 'next=True saved=True' not in text:
            raise ValueError(key)
        put('evidence/mode-wins/'+key+'.txt',text,'Android UI victory and progression')
    from CheckDeviceSession import wave_results
    wave=wave_results((root/'practice/Endless.log').read_text())
    put('evidence/mode-wins/Endless.txt',wave,'Android wave transitions')
if (root/'stars').exists():
    from ScoreParity import compare
    stars=root/'stars'
    result=subprocess.check_output([sys.executable,'-B','Tools/CalibrateStars.py',stars/'sample',stars/'replay',stars/'hold'],text=True)
    from StarValidation import verify as verify_stars
    verify_stars(stars/'post')
    put('evidence/stars/results.txt',result,'recomputed from Play Mode rows')
    put('evidence/stars/thresholds.csv',Path('docs/CAMPAIGN_STARS.csv').read_text(),'fit by level')
    put('evidence/stars/runtime.txt',Path('Assets/SweetHalloween/Resources/CampaignStars.txt').read_text(),'campaign data at '+runtime)
    put('evidence/stars/parity.txt',compare(root),'fixed and variable pacing and mode scores')
    for file in stars.rglob('*'):
        if file.is_file() and file.suffix in ('.csv','.txt','.exit'):
            put('evidence/stars/'+file.relative_to(stars).as_posix(),file.read_text(),'filtered Unity trials')
if (root/'calibration').exists():
    from ScoreParity import compare
    put('evidence/score-parity.txt',compare(root),'every frozen launch')
    result=subprocess.check_output([sys.executable,'-B','Tools/TestScoreParity.py',root/'calibration'],text=True)
    put('evidence/balance-check.txt',result,'independent route and score mutation checks')
    for file in (root/'calibration').rglob('*'):
        if file.is_file() and file.suffix in ('.csv','.txt','.exit'):
            put('evidence/calibration/'+file.relative_to(root/'calibration').as_posix(),
                file.read_text(),'filtered Play Mode observations and holdout checks')
    put('evidence/draft-balance.csv',Path('docs/DRAFT_BALANCE.csv').read_text(),'paired scores and limited policy')
    put('evidence/layouts.txt',Path('Assets/SweetHalloween/Resources/ModeBoards.txt').read_text(),'mode data at '+runtime)
put('REPORT.md',f'''# Ghost Bubble QA
https://github.com/midflow/ghostbubblehalloween/pull/2

Runtime {runtime}
Delivery {head}
{apk_kind} APK (separate) {apk_name} · {len(apk)} bytes
SHA-256 {digest(apk)}

'''+(root/'report.md').read_text(),'QA review')
if journey:
    # All input captures checked above. Preserve distinct states and all event traces.
    selected = {
        'phone': 'menu chapter brief hud victory orbit boosters armed',
        'phone/interactions': 'album locked companion persisted back paused-settings restored continued',
        'phone/vi': 'info settings',
        'tall': 'magic pause',
        'tall/vi': 'menu hud victory',
        'phone/practice': 'Rescue Precision Boss Endless',
        'phone/modes': 'Precision-stages Precision-info Rescue-start Boss-restart Endless-leave',
        'tall/vi/modes': 'Rescue-info Boss-start Precision-settings Endless-info',
        'tall/local': 'menu settings resume after' if local else '',
    }
    keep={f'screenshots/{directory}/{name}.png' for directory,names in selected.items() for name in names.split()}
    keep.update(k for k in entries if k.startswith('screenshots/phone/pressure/') and k.endswith(('-start.png','-end.png','-drop.png','-restored.png')))
    if keep-entries.keys():
        raise ValueError(keep-entries.keys())
    entries={k:v for k,v in entries.items() if not k.startswith('screenshots/') or k in keep}
if (root/'mode-study').exists():
    put('videos/Rescue.mp4',(root/'mode-wins/Rescue.mp4').read_bytes(),'GBQA Android Rescue final shots and result')
    for route in (root/'phone-routes').glob('*.txt'):
        put('evidence/phone-routes/'+route.name,route.read_text(),'Unity 720x1280 input reference')
    for name in ('Rescue-victory','Rescue-next','Rescue-repeat-victory','Precision-victory','Boss-victory','Boss-wounded','Endless-wave'):
        shot=root/('practice/wave-cleared.png' if name=='Endless-wave' else 'mode-wins/'+name+'.png')
        data=shot.read_bytes()
        if struct.unpack('>II',data[16:24]) != (720,1280): raise ValueError(name)
        put('screenshots/phone/results/'+name+'.png',data,'Android touch test')
    if (root/'mode-failures').exists():
        for f in (root/'mode-failures').glob('*'):
            put('evidence/failures/'+f.name,f.read_bytes(),'initial mode UI automation')
if (root/'tactics').is_dir():
    if (root/'initial-boss.png').is_file():
        put('screenshots/failures/initial-boss.png',(root/'initial-boss.png').read_bytes(),'219adff4 missing HP bar binding')
    for label in ('brief','bank','lost','won'):
        shot=(root/'bank-touch'/(label+'.png')).read_bytes()
        if struct.unpack('>II',shot[16:24])!=(720,1280): raise ValueError(label)
        put('screenshots/phone/bank/'+label+'.png',shot,'Android Precision 5')
for original,label in [('overlay/phone/chapter.png','fullscreen-tutorial'),('early-wave/practice/Endless-after.png','early-wave')]:
    if (root/original).is_file():
        put('evidence/failures/'+label+'.png',(root/original).read_bytes(),'initial Android automation failure')
catalog = [{'path':path,'bytes':len(data),'sha256':digest(data),'source':source} for path,(data,source) in entries.items()]
put('ARTIFACTS.json',json.dumps(dict(runtime=runtime,head=head,files=catalog,external_apk=external),indent=2),'payload inventory excluding indices')
put('SHA256SUMS.txt',''.join(digest(data)+'  '+key+'\n' for key,(data,_) in entries.items()),'all entries except this index')
out = Path('Builds')/archive_name
with zipfile.ZipFile(out,'x',compression=zipfile.ZIP_DEFLATED) as z:
    for key,(data,_) in entries.items():
        z.writestr(key,data)
with zipfile.ZipFile(out) as z:
    if z.testzip() or set(z.namelist()) != set(entries):
        raise ValueError('Archive integrity')
    for key,(data,_) in entries.items():
        if digest(z.read(key)) != digest(data):
            raise ValueError(key)
with (out.parent/apk_name).open('xb') as target:
    target.write(apk)
print(out,out.stat().st_size,digest(out.read_bytes()))

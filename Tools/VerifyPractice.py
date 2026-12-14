"""Follow up discovery losses, then replay only earned winning traces in fresh Editors."""
import os, subprocess, sys, re
from pathlib import Path
from ProbePractice import inject,require

def execute(host, path, mode, ids, args, seed=1729):
    with path.with_suffix('.stdout').open('w') as out:
        result = subprocess.run([os.environ['UNITY_EDITOR'],'-batchmode','-projectPath',str(host),
            '-buildTarget','Android','-executeMethod','CampaignSmokeCheck.Run','-auditContacts',
            '-campaignSeed',str(seed),'-practice',mode,'-winLevels',','.join(map(str,ids)),
            '-logFile',str(path),*args],stdout=out,stderr=subprocess.STDOUT)
    path.with_suffix('.exit').write_text(str(result.returncode))
    print(path.name,result.returncode,flush=True)
    rows = [s for s in path.read_text(errors='replace').splitlines() if s.startswith(('CONTACT_', 'WIN_STEP ', 'PRACTICE ', 'CAMPAIGN_SMOKE result=', 'SHOT level='))]
    path.with_suffix('.txt').write_text('\n'.join(rows)+'\n')
    require(not any(s.startswith('CONTACT_DRIFT') for s in rows),'Contact mismatch')
    return result.returncode

def collect(path, catalog, routes):
    steps = []
    seen = set()
    for row in path.read_text().splitlines():
        if row.startswith('WIN_STEP '):
            steps.append(row.split()[-1])
        if row.startswith('PRACTICE '):
            d = dict(field.split('=') for field in row.split()[1:])
            level = int(d['level'])
            require(catalog[int(d['stage'])-1]==level and len(steps)==int(d['sequence']),row)
            seen.add(level)
            if d['result']=='Win':
                require(int(d['progress'])>=int(d['target']) and steps[-1].endswith(',Win'),row)
                routes[level] = steps
            steps = []
    require(not steps,'Incomplete shot series')
    return seen

def run(root):
    host = root/'host'
    out = root/'verification'
    out.mkdir()
    source = (host/'Assets/SweetHalloween/Scripts/Specials/ChallengeRules.cs').read_text()
    ids = list(map(int,re.findall(r'^        \((\d+),',source,re.M)))
    require(len(set(ids))==len(ids)==30,'Catalogue')
    driver = host/'Assets/SweetHalloween/Editor/CampaignSmokeCheck.cs'
    inject(driver,'ChallengeRun.Begin(UnityWinSearch.Practice, levelIndex+1);',
            'ChallengeRun.Begin(UnityWinSearch.Practice, Array.IndexOf(new int[]{'+','.join(map(str,ids))+'},Levels[levelIndex])+1);')
    report = []
    ok = True
    for mode in ('Precision','Rescue','Boss'):
        catalog = ids[:15] if mode=='Boss' else ids
        routes = {}
        require(collect(root/(mode+'.txt'),catalog,routes)==set(catalog),'Missing discovery')
        for strategy in (1,4,7):
            missing = [i for i in catalog if i not in routes]
            if not missing: break
            path = out/f'{mode}-search{strategy}.log'
            execute(host,path,mode,missing,['-seekWins','-strategy',str(strategy),'-searchAttempts','3'])
            require(collect(path.with_suffix('.txt'),catalog,routes)==set(missing),'Incomplete search')
        inputs = out/mode
        inputs.mkdir()
        for level,steps in routes.items():
            (inputs/f'{level:03}-1729.csv').write_text('\n'.join(steps)+'\n')
        path = out/f'{mode}-replay.log'
        found = [i for i in catalog if i in routes]
        rc = execute(host,path,mode,found,['-verifyWins','-winFolder',str(inputs)])
        replayed = {}
        collect(path.with_suffix('.txt'),catalog,replayed)
        require(not rc and replayed==routes,'Independent verification failed')
        missing = [i+1 for i,level in enumerate(catalog) if level not in routes]
        report.append(f'{mode} verified {len(routes)}/{len(catalog)} at seed 1729, {sum(map(len,routes.values()))} shots, unproven stages {missing}')
        ok &= not missing
        (out/'summary.txt').write_text('\n'.join(report)+'\n')
        print(report[-1],flush=True)
    return ok

if __name__=='__main__':
    sys.exit(0 if run(Path(sys.argv[1]).resolve()) else 1)

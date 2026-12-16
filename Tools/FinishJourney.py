"""Recover winning later search attempts, then replay them without search.
Use with an isolated CampaignJourney output. Keep the original losses intact.
"""
import os,re,shutil,subprocess,sys
from pathlib import Path
from CheckPhysicsReplay import require

def run(root):
    require(root.is_relative_to(Path('Builds').resolve()),'isolated host')
    host=root/'host'
    output=root/'verified'
    output.mkdir()
    status=dict(line.split(',') for line in (root/'results.csv').read_text().splitlines()[1:])
    require(set(map(int,status))==set(range(1,151)),'missing levels')
    missing=[int(k) for k,v in status.items() if v!='VERIFIED']
    def launch(key,levels,args):
        log=output/(key+'.log')
        with log.with_suffix('.stdout').open('w') as stream:
            rc=subprocess.run([os.environ['UNITY_EDITOR'],'-batchmode','-projectPath',str(host),'-buildTarget','Android',
                '-executeMethod','CampaignSmokeCheck.Run','-campaignSeed','1729','-campaignNoBoosts','-auditContacts',
                '-winLevels',','.join(map(str,levels)),'-logFile',str(log),*args],stdout=stream,stderr=subprocess.STDOUT).returncode
        log.with_suffix('.exit').write_text(str(rc))
        lines=log.read_text(errors='replace').splitlines()
        require(not any('Exception:' in l or l.startswith('CONTACT_DRIFT') for l in lines),key)
        require(all(any(l.startswith(f'WIN_RUN level={i} ') for l in lines) for i in levels),key)
        print(key,levels,rc,flush=True)
        return rc,lines
    def route(i): return host/f'Builds/WinSearch/60x2/{i:03}-1729.csv'
    for strategy in (3,6,9,12):
        need=[i for i in missing if not route(i).exists()]
        if not need: break
        launch('strategy'+str(strategy),need,['-seekWins','-strategy',str(strategy),'-searchAttempts','3'])
    found=[i for i in missing if route(i).exists()]
    for i in found: shutil.copyfile(route(i),output/route(i).name)
    if found:
        rc,lines=launch('replay',found,['-verifyWins','-winFolder',str(output)])
        require(rc==0 and 'CAMPAIGN_SMOKE result=0' in lines and not any(l.startswith('WIN_PLAN ') for l in lines),'replay')
        for i in found:
            actual=[l.split()[-1] for l in lines if l.startswith(f'WIN_STEP level={i} ')]
            require(actual==route(i).read_text().splitlines() and actual[-1].endswith(',Win'),str(i))
            status[str(i)]='VERIFIED'
    (output/'results.csv').write_text('id,seed1729\n'+''.join(f'{k},{v}\n' for k,v in status.items()))
    require(all(v=='VERIFIED' for v in status.values()),'unverified levels remain')
    print('150 independent wins including 51 isolated candidates')
if __name__=='__main__': run(Path(sys.argv[1]).resolve())

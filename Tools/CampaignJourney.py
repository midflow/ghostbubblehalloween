"""Independent no-booster Play Mode sessions. Generated XML stays in a disposable host."""
import csv, re, shutil, subprocess, os, sys
from pathlib import Path
import xml.etree.ElementTree as ET
from ProbePractice import inject,require

def write_candidates(folder):
    with open('Tools/Campaign/Candidates.tsv') as stream:
        for row in csv.DictReader(stream,delimiter='\t'):
            stage=ET.parse(folder/'1.txt')
            props=dict(GM=row['mode'],COLORS=row['colors'],LMT=row['budget'],OPENING_SHOTS=row['opening'],
                       STAR1=row['star1'],STAR2=row['star2'],STAR3=row['star3'])
            for item in stage.findall('.//property'):
                item.set('value',props[item.get('name')])
            cells=row['rows'].replace('/','').ljust(770,'.')
            require(len(cells)==len(stage.findall('.//tile'))==770,'dimensions')
            for item,c in zip(stage.findall('.//tile'),cells):
                item.set('gid',str({'.':0,'#':20,**dict(zip('abcde',range(11,16)))}.get(c,c)))
            stage.write(folder/(row['id']+'.txt'),encoding='utf-8',xml_declaration=True)

def prepare(root):
    require(root.is_relative_to(Path('Builds').resolve()),'Use Builds')
    root.mkdir()
    host=root/'host'
    for name in ('Assets','Packages','ProjectSettings'):
        shutil.copytree(name,host/name)
    assets=host/'Assets/SweetHalloween'
    folder=assets/'Resources/Levels'
    write_candidates(folder)
    driver=assets/'Editor/UnityWinSearch.cs'
    inject(driver,'LevelData.mode!=ModeGame.Vertical','LevelData.mode!=LevelData.ReadMode(id)')
    inject(driver,'(id==48?10:25)','int.Parse(System.Xml.Linq.XDocument.Parse(Resources.Load<TextAsset>("Levels/"+id).text).Descendants("property").Single(p=>(string)p.Attribute("name")=="LMT").Attribute("value").Value)')
    inject(driver,'board.Detached(false,drop);','board.Detached(LevelData.mode==ModeGame.Rounded,drop);')
    inject(driver,'if (game.TargetCounter1+rescued>=6)','if (LevelData.mode==ModeGame.Rounded ? board.GhostFree() : game.TargetCounter1+rescued>=6)')

def run(root,filter_ids=None):
    prepare(root)
    routes=root/'routes'
    routes.mkdir()
    ids=list(range(100,151))+list(range(1,100))
    if filter_ids: ids = [i for i in ids if i in filter_ids]
    results={i:'NOT_RUN' for i in ids}
    def batch(group,verify):
        key=('replay' if verify else 'seek')+str(group[0])
        log=root/(key+'.log')
        with (root/(key+'.stdout')).open('w') as stream:
            rc=subprocess.run([os.environ['UNITY_EDITOR'],'-batchmode','-projectPath',str(root/'host'),'-buildTarget','Android',
                '-executeMethod','CampaignSmokeCheck.Run','-campaignSeed','1729','-campaignNoBoosts','-auditContacts',
                '-winLevels',','.join(map(str,group)),'-verifyWins' if verify else '-seekWins','-winFolder',str(routes),
                '-logFile',str(log)],stdout=stream,stderr=subprocess.STDOUT).returncode
        (root/(key+'.exit')).write_text(str(rc))
        lines=log.read_text(errors='replace').splitlines()
        events=[s for s in lines if s.startswith(('WIN_RUN ','WIN_STEP ','CONTACT_','SHOT level=','CAMPAIGN_SMOKE result='))]
        (root/(key+'.txt')).write_text('\n'.join(events)+'\n')
        good=[]
        for i in group:
            run=next((s for s in events if s.startswith(f'WIN_RUN level={i} ')),None)
            if not run:
                results[i]='INCOMPLETE'
                continue
            if any(s.startswith(f'CONTACT_DRIFT level={i} ') for s in events):
                results[i]='DRIFT'
            elif run.endswith('result=Win'):
                results[i]='VERIFIED' if verify and rc==0 and 'CAMPAIGN_SMOKE result=0' in events else 'FOUND'
                good.append(i)
            else: results[i]='UNPROVEN'
        print(key,rc,len(good),flush=True)
        return good
    for offset in range(0,len(ids),10):
        group=ids[offset:offset+10]
        found=batch(group,False)
        for i in found:
            shutil.copyfile(root/f'host/Builds/WinSearch/60x2/{i:03}-1729.csv',routes/f'{i:03}-1729.csv')
        if found: batch(found,True)
        (root/'results.csv').write_text('id,seed1729\n'+''.join(f'{i},{results[i]}\n' for i in sorted(ids)))
    return all(v=='VERIFIED' for v in results.values())

if __name__=='__main__':
    sys.exit(0 if run(Path(sys.argv[1]).resolve(),set(map(int,sys.argv[2:]))) else 1)

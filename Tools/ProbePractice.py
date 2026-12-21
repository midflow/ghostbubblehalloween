"""Isolated Play Mode discovery on challenge boards, outside the pinned campaign gates.
Only Editor drivers in a fresh QA host are adapted. Keep losses and return failure
for any unproven stage. Never promote content or change XML budgets here.
"""
from pathlib import Path
import os, re, shutil, subprocess, sys
from CheckPhysicsReplay import require

def inject(file, before, after):
    src = file.read_text()
    require(src.count(before)==1, 'Editor driver changed: '+before)
    file.write_text(src.replace(before,after))

def catalog(host):
    lines=(host/'Assets/SweetHalloween/Resources/ModeBoards.txt').read_text().splitlines()
    groups={}
    for line in lines:
        mode,stage,identity,anchors,cells=line.split()
        group=groups.setdefault(mode,[])
        require(int(stage)==len(group)+1,'stage order')
        group.append(identity)
    ids=groups['Rescue']
    require(len(set(ids))==len(ids)==30 and ids==groups['Precision']==groups['Endless']
            and ids[:15]==groups['Boss'],'mode routes')
    return ids

def prepare(out):
    require(out.is_relative_to(Path('Builds').resolve()), 'Use Builds')
    out.mkdir()
    host = out/'host'
    for name in ('Assets','Packages','ProjectSettings'):
        shutil.copytree(name,host/name)
    editor = host/'Assets/SweetHalloween/Editor'
    inject(editor/'CampaignSmokeCheck.cs','PlayerPrefs.SetInt("OpenLevel", Levels[levelIndex]);',
           '''ChallengeRun.Begin(UnityWinSearch.Practice, levelIndex+1);
            if (ChallengeRun.Level != Levels[levelIndex]) throw new InvalidOperationException("Stage ID drift");''')
    driver = editor/'UnityWinSearch.cs'
    inject(driver,'    static readonly int Seed', '''    public static readonly ChallengeMode Practice =
        (ChallengeMode)Enum.Parse(typeof(ChallengeMode),Option("-practice","None"));
    static readonly int Seed''')
    inject(driver,'(id==48?10:25)','new ChallengeRules(Practice, ChallengeRun.Wave).Shots')
    inject(driver,'Debug.Log($"WIN_RUN level=', '''if (!ChallengeRun.Finished || ChallengeRun.Won != (phase==ShotPhase.Win))
                throw new InvalidDataException("Mode result disagrees");
            Debug.Log($"PRACTICE mode={Practice} stage={ChallengeRun.Wave} level={id} sequence={Rows.Count} progress={ChallengeRun.Progress} target={ChallengeRun.Target} result={phase}");
            Debug.Log($"WIN_RUN level=''')
    return host

def summarize(out):
    passed = True
    report = []
    for mode,count in [('Precision',30),('Rescue',30),('Boss',15)]:
        log = out/(mode+'.log')
        lines = log.read_text(errors='replace').splitlines()
        rows = [s for s in lines if s.startswith('PRACTICE ')]
        wins = [s for s in rows if s.endswith('result=Win')]
        ids = [int(re.search(r'stage=(\d+)',s)[1]) for s in rows]
        gates = (len(wins)==count and ids==list(range(1,count+1)) and
                 'CAMPAIGN_SMOKE result=0' in lines and log.with_suffix('.exit').read_text()=='0')
        passed &= gates
        evidence = [s for s in lines if s.startswith(('PRACTICE ','CONTACT_','SHOT level=','WIN_STEP ','CAMPAIGN_SMOKE result='))]
        (out/(mode+'.txt')).write_text('\n'.join(evidence)+'\n')
        report.append(f'{mode} seed 1729, wins {len(wins)}/{count}, observed {len(rows)}, gate {gates}, unproven '+str(sorted(set(range(1,count+1))-{int(re.search(r"stage=(\d+)",s)[1]) for s in wins})))
    (out/'summary.txt').write_text('\n'.join(report)+'\n')
    print(*report,sep='\n')
    return passed

def run(out):
    host = prepare(out)
    ids = catalog(host)
    require(len(ids)==30, 'Catalogue changed')
    for mode in ('Precision','Rescue','Boss'):
        log = out/(mode+'.log')
        with log.with_suffix('.stdout').open('w') as stream:
            result = subprocess.run([os.environ['UNITY_EDITOR'],'-batchmode','-projectPath',str(host),
                '-buildTarget','Android','-executeMethod','CampaignSmokeCheck.Run','-seekWins','-auditContacts',
                '-campaignSeed','1729','-practice',mode,'-winLevels',','.join(ids[:15] if mode=='Boss' else ids),
                '-logFile',str(log)], stdout=stream,stderr=subprocess.STDOUT)
        log.with_suffix('.exit').write_text(str(result.returncode))
        print(mode,'exit',result.returncode,flush=True)
    return summarize(out)

if __name__ == '__main__':
    sys.exit(0 if run(Path(sys.argv[1]).resolve()) else 1)

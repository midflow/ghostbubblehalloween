"""Run isolated Unity shot search and trace verification for Tết. Never edit the game driver in-place."""
import sys, shutil, os
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from Seals.catalog import regular
from VerifyPractice import execute, inject, require

out=Path(sys.argv[1]).resolve()
require(out.is_relative_to(Path('Builds/G09').resolve()),'Use Builds/G09')
host=out/'host'
editor=host/'Assets/SweetHalloween/Editor'
policy=os.environ.get('TET_POLICY','full')
require(policy in ('full','restricted','swap'),'Unknown solver policy')
if not host.exists():
    for name in ('Assets','Packages','ProjectSettings'):
        shutil.copytree(name,host/name)
    inject(editor/'CampaignSmokeCheck.cs','PlayerPrefs.SetInt("OpenLevel", Levels[levelIndex]);',
           'if (!ChallengeRun.BeginTet(Levels[levelIndex])) throw new InvalidOperationException("Tết access");')
    driver=editor/'UnityWinSearch.cs'
    if policy!='full':
        inject(driver,'action<=4','action<=0' if policy=='restricted' else 'action<=1')
        (out/policy).touch()
    inject(driver,'(id==48?10:25)','new ChallengeRules(ChallengeRun.Mode,ChallengeRun.Wave).Shots')
    inject(driver,'Debug.Log($"WIN_RUN level=', '''if (!ChallengeRun.Finished || ChallengeRun.Won != (phase==ShotPhase.Win))
                throw new InvalidDataException("Mode result disagrees");
            Debug.Log($"PRACTICE mode={ChallengeRun.Mode} stage={ChallengeRun.SeasonStage} level={id} sequence={Rows.Count} progress={ChallengeRun.Progress} target={ChallengeRun.Target} result={phase}");
            Debug.Log($"WIN_RUN level=''')
ids=list(map(int,sys.argv[4:])) or list(regular)
require(set(ids)<=set(regular),"Use Seals/run.sh for fixed queues")
opt=sys.argv[3]
args=['-seekWins','-strategy',opt] if opt.isdigit() else ['-verifyWins','-winFolder',str(Path(opt).resolve())]
log=out/(sys.argv[2]+'.log')
require(not log.exists(),'Keep prior evidence')
require(all((out/p).exists()==(policy==p) for p in ('restricted','swap')),'Wrong strategy host')
code=execute(host,log,'Rescue',ids,args,int(os.environ.get('TET_SEED','1729')))
wins=[x for x in log.with_suffix('.txt').read_text().splitlines() if x.startswith('PRACTICE ') and x.endswith('result=Win')]
print(len(wins),'/',len(ids))
sys.exit(code or int(len(wins)!=len(ids)))

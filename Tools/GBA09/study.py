"""Batch real Unity play sessions. Only modifies an isolated host. No tap at an invalid cell."""
import os,sys,subprocess,csv,json,concurrent.futures,shutil
from pathlib import Path
from Seals.catalog import regular
seeds=[1729,17,97,509,2027,7919,42,2026,*[101+73*i for i in range(22)]]
assert len(set(seeds))==30
def stage(host):
    for name in ('Assets','Packages','ProjectSettings'):shutil.copytree(name,host/name)
    assets=host/'Assets/SweetHalloween'
    def replace(path,a,b):
        text=path.read_text()
        assert text.count(a)==1,a
        path.write_text(text.replace(a,b))
    level=assets/'Scripts/Bubbles/LevelData.cs'
    replace(level,'TestSeed = seed;', '''AttemptSeed = int.Parse(Environment.GetEnvironmentVariable("TET_RUN_SEED") ?? seed.ToString());
            TestSeed = AttemptSeed;''')
    edit=assets/'Editor'
    driver=edit/'UnityWinSearch.cs'
    replace(edit/'CampaignSmokeCheck.cs','PlayerPrefs.SetInt("OpenLevel", Levels[levelIndex]);','''UnityWinSearch.SetTrial(levelIndex);
            if (!ChallengeRun.BeginTet(Levels[levelIndex])) throw new InvalidOperationException("Trial unavailable");''')
    replace(driver,'static readonly int Seed = int.Parse(Option("-campaignSeed","1729"));','''static int Seed, policy;
    static string[] cases=File.ReadAllLines("study.txt");
    public static void SetTrial(int index)
    {
        var spec=cases[index].Split(' ');
        Seed=int.Parse(spec[1]);
        policy=int.Parse(spec[2]);
        Environment.SetEnvironmentVariable("TET_RUN_SEED",Seed.ToString());
        Debug.Log("STUDY "+cases[index]);
    }''')
    replace(driver,'(id==48?10:25)','new ChallengeRules(ChallengeRun.Mode,ChallengeRun.Wave).Shots')
    replace(driver,'Strategy*7919 + game.Session.Sequence','policy<10 ? Seed*7381+policy*12347+game.Session.Sequence*110351 : Strategy*7919 + game.Session.Sequence')
    replace(driver,'if (value<=best) continue;', '''if(policy<10) value=random.NextDouble();
                if(policy==10) value=(pop?group.Count:0)+random.NextDouble()*.01;
                if (value<=best) continue;''')
    anchor='// A static probe cannot predict a moving Orbit.'
    replace(driver,anchor,'''if (ChallengeRun.Timed && ChallengeRun.Finished && !ChallengeRun.Won &&
            ChallengeRun.Failure=="time" && ChallengeRun.Pressure.Expired && game.Session.Sequence==Rows.Count)
        {
            Debug.Log($"OUTCOME Lose {Rows.Count} {LevelData.LimitAmount} time");
            errors++;
            plan=null; swapped=false; Rows.Clear(); Seen.Clear();
            Time.captureDeltaTime=0; Time.timeScale=1;
            return true;
        }
        '''+anchor)
    replace(driver,'Debug.Log($"WIN_RUN level=', '''if(!ChallengeRun.Finished || ChallengeRun.Won!=(phase==ShotPhase.Win))
                throw new InvalidDataException("Result mismatch");
            Debug.Log($"OUTCOME {phase} {Rows.Count} {LevelData.LimitAmount} end");
            Debug.Log($"WIN_RUN level=''')
def run(root,idx,jobs,strategy=2):
    host=root/str(idx)
    if not host.exists():stage(host)
    logs=root/'logs'
    logs.mkdir(exist_ok=True)
    for part in range(0,len(jobs),120):
        spec=jobs[part:part+120]
        base=logs/f'{idx}-{part}'
        if base.with_suffix('.csv').exists():continue
        (host/'study.txt').write_text(''.join('%d %d %d\n'%row for row in spec))
        log=base.with_suffix('.log')
        assert not log.exists()
        with base.with_suffix('.stdout').open('w') as out:
            code=subprocess.call([os.environ['UNITY_EDITOR'],'-batchmode','-job-worker-count','2','-projectPath',str(host),'-buildTarget','Android',
                '-executeMethod','CampaignSmokeCheck.Run','-seekWins','-strategy',str(strategy),'-auditContacts',
                '-campaignSeed','1729','-practice','Rescue','-winLevels',','.join(str(row[0]) for row in spec),
                '-logFile',str(log)],stdout=out,stderr=subprocess.STDOUT)
        base.with_suffix('.exit').write_text(str(code))
        text=log.read_text(errors='replace')
        rows=[]
        data=[]
        for line in text.splitlines():
            if line.startswith('STUDY '):
                key=tuple(map(int,line.split()[1:]))
                assert key==spec[len(rows)]
                data=[]
            if line.startswith('WIN_STEP '):data.append(line.split()[-1])
            if line.startswith('OUTCOME '):
                _,status,count,left,end=line.split()
                assert len(data)==int(count) and status in ('Win','Lose')
                rows.append([*key,status,count,left,end,'|'.join(data)])
        lost=int(any(r[3]=='Lose' for r in rows))
        assert len(rows)==len(spec) and 'CONTACT_DRIFT' not in text and code==lost and f'CAMPAIGN_SMOKE result={lost}' in text,(base,len(rows),code)
        with base.with_suffix('.csv').open('w') as f:
            w=csv.writer(f,lineterminator='\n')
            w.writerow(['stage','seed','policy','result','shots','left','end','inputs'])
            w.writerows(rows)
        print(base.name,len(rows),flush=True)
if __name__=='__main__':
    root=Path(sys.argv[1]).resolve()
    assert root.is_relative_to(Path('Builds/G09').resolve()) and not root.exists()
    levels=list(map(int,sys.argv[3:])) or regular
    assert set(levels)<=set(regular)
    root.mkdir(parents=True)
    jobs=[(n,s,p) for n in levels for s in seeds for p in [11,10,*range(10)]]
    count=int(sys.argv[2])
    with concurrent.futures.ThreadPoolExecutor(count) as pool:
        results=[pool.submit(run,root,i,[x for j,x in enumerate(jobs) if j//12%count==i]) for i in range(count)]
        for r in results:r.result()

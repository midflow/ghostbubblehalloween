from ProbePractice import catalog as mode_ids
"""Exercise 60 real Endless waves in a fresh Editor host. Keep losses visible."""
import re,sys
from pathlib import Path
from ProbePractice import prepare,inject,require
from VerifyPractice import execute

def run(out,phone=False,seed=1729,fps=None):
    host = prepare(out)
    base = host/'Assets/SweetHalloween'
    ids = mode_ids(host)
    ids = ids[:1] if phone else ids*2
    if phone:
        # The final shot triggers a scene switch before the next Tick can emit WIN_STEP.
        inject(base/'Editor/UnityWinSearch.cs','        pending = $"{angle},{swap},{mask},{Color(loaded)},{hash}";',
               '        pending = $"{angle},{swap},{mask},{Color(loaded)},{hash}"; Debug.Log($"WAVE_INPUT {pending}");')
        view=base/'Scripts/GUI/PortraitViewport.cs'
        inject(view,'var size = new Vector2Int(Screen.width, Screen.height);','var size = new Vector2Int(720,1280);')
        inject(view,'Rect safeArea = Screen.safeArea;', 'Rect safeArea = new Rect(0,0,720,1280);')
    smoke = base/'Editor/CampaignSmokeCheck.cs'
    driver = base/'Editor/UnityWinSearch.cs'
    inject(driver,'    static int budget;', '''    public static void Advanced()
    {
        Rows.Clear();
        Seen.Clear();
        pending = null;
        swapped = false;
        plan = null;
    }
    static int budget;''')
    # A successful Endless shot enqueues the next game scene immediately.
    # Observe the actual wave transition before trying to access the old controller.
    inject(smoke,'                var controller = mainscript.Instance;\n                if (activeScene.handle', '''                if (ChallengeRun.Wave == levelIndex + 2)
                {
                    Debug.Log($"WAVE_ADVANCE stage={levelIndex+1} next={ChallengeRun.Wave}");
                    UnityWinSearch.Advanced();
                    deadline = EditorApplication.timeSinceStartup + 30;
                    if (++levelIndex == Levels.Length) Finish(differences==0 ? 0 : 1);
                    return;
                }
                var controller = mainscript.Instance;
                if (activeScene.handle''')
    inject(base/'Scripts/Specials/ChallengeRun.cs','            if (rules.ChargeWave(board.Damaged))',
           '            Debug.Log("WAVE_HIT "+(board.Damaged ? 1 : 0));\n            if (rules.ChargeWave(board.Damaged))')
    inject(base/'Scripts/Specials/ChallengeRun.cs','            PreviousCleared = Progress;',
           '            Debug.Log($"WAVE_TIMING wave={Wave} tick={Pressure.tick}");\n            PreviousCleared = Progress;')
    path = out/'Endless.log'
    rc = execute(host,path,'Endless',ids,['-seekWins']+(['-contactFps',str(fps)] if fps else []),seed)
    lines = path.read_text(errors='replace').splitlines()
    evidence = [s for s in lines if s.startswith(('WAVE_TIMING ','GB_PRESSURE ','GB_DROP ','CONTACT_','SHOT level=','WAVE_ADVANCE ','WAVE_HIT ','PRACTICE ','CAMPAIGN_SMOKE result='))]
    path.with_suffix('.txt').write_text('\n'.join(evidence)+'\n')
    if phone:
        require(rc==0 and 'WAVE_ADVANCE stage=1 next=2' in evidence,'phone wave')
        return True
    return review(out,ids,evidence,rc,seed)

def review(out,ids,evidence,rc,seed=1729):
    count = wins = turns = streak = bonus = hits = 0
    for event in evidence:
        if event.startswith('WAVE_HIT '):
            hits += 1
            streak = streak+1 if event=='WAVE_HIT 1' else 0
            if streak==3: bonus=1
        if event.startswith('SHOT '):
            turns += 1
            fields = dict(v.split('=',1) for v in event.split()[1:])
            require(fields['level']==ids[count] and int(fields['seq'])==turns and
                    # A winning shot exits Boundary before streak accounting.
                    hits==turns-int(fields['result']=='Win') and int(fields['left'])==max(8,15-count//2)-turns+bonus,'Wave or budget changed')
            if fields['result']!='Ready':
                count += 1
                turns = streak = bonus = hits = 0
                if fields['result']=='Win':
                    require(int(fields['seq'])>=min(6,4+(count-1)//8),'single cascade skipped lanterns')
                    wins += 1
                    require(f'WAVE_ADVANCE stage={count} next={count+1}' in evidence,'Missing wave advance')
    summary = f'Endless seed {seed}, {wins}/60 wins, {count} terminals, editor exit {rc}'
    print(summary)
    (out/'summary.txt').write_text(summary+'\n')
    return rc==0 and count==wins==60

if __name__=='__main__':
    sys.exit(0 if run(Path(sys.argv[1]).resolve(),seed=int(sys.argv[2]) if len(sys.argv)>2 else 1729,fps=int(sys.argv[3]) if len(sys.argv)>3 else None) else 1)

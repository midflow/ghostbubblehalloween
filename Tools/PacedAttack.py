"""Limit decisions to one per three active seconds. Only the disposable input driver waits."""
import sys
from pathlib import Path
from ProbePractice import prepare,inject,require
from VerifyPractice import execute

def run(root,policy):
    host=prepare(root)
    driver=host/'Assets/SweetHalloween/Editor/UnityWinSearch.cs'
    if policy=='limited':
        inject(driver,'action<=4','action<=0')
        inject(driver,'int angle = n-Range;', 'int angle = n-Range; if (angle%5!=0) continue;')
    inject(driver,'    static (int angle,int swap,int mask)? plan;', '''    static int nextInput;
    static (int angle,int swap,int mask)? plan;''')
    inject(driver,'        if (pending!=null)\n        {','''        if (pending==null && ChallengeRun.Finished && game.Session.Phase==ShotPhase.Lose)
        {
            if (ChallengeRun.Failure!="time" || game.Session.Sequence!=Rows.Count)
                throw new InvalidOperationException("Unexpected terminal");
            Debug.Log($"PACED_TIMEOUT stage={id} shots={Rows.Count} tick={ChallengeRun.Pressure.tick}");
            errors++;
            Rows.Clear();
            Seen.Clear();
            swapped=false;
            plan=null;
            Time.captureDeltaTime=0;
            Time.timeScale=1;
            return true;
        }
        if (pending!=null)
        {''')
    inject(driver,'        if (plan==null)\n        {','''        if (plan==null)
        {
            if (Rows.Count==0) nextInput=60;
            if (ChallengeRun.Pressure.tick<nextInput) return false;
            nextInput=ChallengeRun.Pressure.tick+60;''')
    path=root/'paced.log'
    code=execute(host,path,'TimeAttack',list(range(1,21)),['-seekWins','-campaignNoBoosts'],1729)
    lines=path.read_text(errors='replace').splitlines()
    ev=[s for s in lines if s.startswith(('GB_END ','GB_PRESSURE ','PACED_TIMEOUT ','GB_RUNE '))]
    path.with_suffix('.events').write_text('\n'.join(ev)+'\n')
    ends=[s for s in ev if s.startswith('GB_END ')]
    require(len(ends)==20 and not any('Exception:' in s for s in lines),'incomplete paced run')
    wins=sum('reason=clear' in s for s in ends)
    require(code==int(wins<20) and sum('reason=time' in s for s in ends)==20-wins,'unexpected failure')
    print(policy,wins,'wins',20-wins,'timeouts')

if __name__=='__main__':
    run(Path(sys.argv[1]).resolve(),sys.argv[2])

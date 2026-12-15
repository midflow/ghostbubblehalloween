"""Vary only the legal first contact. Keep the rest of the Unity policy identical."""
import sys,re,csv
from pathlib import Path
from ProbePractice import prepare,inject,require
from VerifyPractice import execute

def run(root):
    host=prepare(root)
    editor=host/'Assets/SweetHalloween/Editor'
    inject(editor/'CampaignSmokeCheck.cs','ChallengeRun.Begin(UnityWinSearch.Practice, levelIndex+1);',
           '''UnityWinSearch.Opening=levelIndex;
            ChallengeRun.Begin(UnityWinSearch.Practice, 20);''')
    driver=editor/'UnityWinSearch.cs'
    inject(driver,'    static int attempt;', '    public static int Opening;\n    static int attempt;')
    inject(driver,'        var source = game.creatorBall.Board.Model;', '''        int first=-1;
        if (game.Session.Sequence==0)
        {
            var legal=paths.Select((p,i)=>(p.cell,p.banks,angle:i-Range))
                .Where(x=>x.banks>0 && Math.Sign(x.angle)==ChallengeRun.NextWall && x.cell>=0)
                .Select(x=>x.cell).Distinct().ToList();
            first=legal[(Opening/2)%legal.Count];
            Debug.Log($"FIRST index={Opening} cell={first} choices={legal.Count}");
        }
        var source = game.creatorBall.Board.Model;''')
    inject(driver,'                int wall = ChallengeRun.NextWall;', '''                if (first>=0 && (cell!=first || action!=Opening%2)) continue;
                int wall = ChallengeRun.NextWall;''')
    inject(driver,'if (swap==1 && Color(loaded)==Color(reserve))','if (first<0 && swap==1 && Color(loaded)==Color(reserve))')
    log=root/'routes.log'
    code=execute(host,log,'Precision',[68]*20,['-seekWins','-campaignNoBoosts'])
    analyze(root)

def analyze(root):
    log=root/'routes.log'
    code=int(log.with_suffix('.exit').read_text())
    text=log.read_text(errors='replace')
    starts=re.findall(r'^FIRST index=(\d+) cell=(\d+) choices=(\d+)',text,re.M)
    shots=re.findall(r'^WIN_STEP level=68 turn=1 (-?\d+),(\d+),0,(\d+),\w+,(\d+),([1-9]),(\w+)',text,re.M)
    ends=re.findall(r'^PRACTICE mode=Precision stage=20 level=68 sequence=(\d+) progress=(\d+) target=6 result=(Win|Lose)',text,re.M)
    require(len(starts)==len(shots)==len(ends)==20 and 'Exception:' not in text,'missing opening')
    require(code==int(any(r[-1]=='Lose' for r in ends)),'driver failure')
    seen={}
    outcomes={}
    require([int(r[0]) for r in starts]==list(range(20)) and len({r[1] for r in starts})==10,'contact coverage')
    continuations=[tuple(re.findall(r'^WIN_STEP level=68 turn=(?!1 )(.+)$',part,re.M)) for part in text.split('FIRST index=')[1:]]
    for (i,cell,count),shot,end in zip(starts,shots,ends):
        require(shot[3]==cell and int(shot[1])==int(i)%2,'changed opening')
        # Different bank cells can collapse into the same board. Keep those contacts distinct.
        # A swap between identical colors must preserve all subsequent inputs and results.
        key=shot[0],shot[2],shot[3]
        outcome=shot[4:]+end+continuations[int(i)]
        require(outcomes.setdefault(key,outcome)==outcome,'inconsistent same start')
        seen.setdefault(key,shot+end)
    with (root/'results.csv').open('w') as stream:
        w=csv.writer(stream,lineterminator='\n')
        w.writerow('angle swap color cell banks hash shots progress result'.split())
        w.writerows(seen.values())
    print(len(seen),'distinct starts, wins',sum(s[-1]=='Win' for s in seen.values()),'available bank cells',count)

if __name__=='__main__':
    (analyze if '--analyze' in sys.argv else run)(Path(sys.argv[1]).resolve())

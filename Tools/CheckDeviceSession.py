"""Check a fresh offline emulator session in capture order, within one UTC day."""
from pathlib import Path
import re
import sys

SHOT = re.compile(r'SHOT level=(\d+) seed=(-?\d+) seq=(\d+) .*?before=(\w+) after=(\w+) left=(\d+) result=(\w+) cast=(\S+) earned=(\w+)')
WIN = re.compile(r'VILLAGE_VICTORY level=1 score=(\d+) stars=(\d+) coins=(\d+) gems=(\d+)')


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def sample(path, budget, endless=False):
    text = path.read_text(errors='replace')
    require(not re.search('E Unity|FATAL EXCEPTION|ANR in ', text), str(path))
    shots = SHOT.findall(text)
    require(len(shots)==text.count('SHOT level=') and
            (len(shots)>=5 and shots[-2][6]=='Win' and shots[-1][2]=='1' if endless else len(shots)==3), f'{path} shot count')
    wave = 0
    # This fixture must clear wave 1 in exactly four damaging turns. The
    # lantern guard then proves the first three were consecutive hits.
    if endless:
        require(len(shots)==5 and shots[3][6]=='Win','expected four-hit Wave opening and one follow-up')
    for index, (level, seed, seq, before, after, left, result, cast, earned) in enumerate(shots):
        if index and shots[index-1][6] == 'Win':
            require(endless and level != shots[index-1][0], f'{path} unexpected restart')
            wave = index
        if index == wave:
            require(index or level == '1', f'{path} opening')
        else:
            previous = shots[index-1]
            require(previous[6] == 'Ready' and previous[:2] == (level, seed) and
                    previous[4] == before, f'{path} broken shot chain')
        bonus=int(endless and wave==0 and index>=2)
        require(int(seq) == index-wave+1 and int(left) == budget-int(seq)+bonus, f'{path} budget')
    require(not endless or wave > 0, 'Missing Endless transition')
    return shots, WIN.findall(text)


def wave_results(text):
    # The third touch can also clear the new wave. Require one ordered summary
    # per real win and no summaries for shots that left the board in play.
    events=[]
    pending=False
    last_score=0
    for line in text.splitlines():
        if 'SHOT level=' in line:
            require(not pending,'missing wave before next shot')
            pending=' result=Win ' in line
        elif 'GB_WAVE_CLEAR ' in line:
            result=line[line.index('GB_WAVE_CLEAR '):].strip()
            entry=re.fullmatch(r'GB_WAVE_CLEAR wave=(\d+) count=(\d+) target=(\d+) score=(\d+)',result)
            require(pending and entry,'duplicate or unearned wave')
            index,count,target,score=map(int,entry.groups())
            require(index==len(events)+1 and target==12+min(index-1,10)*2 and count>=target and
                    score>=last_score,'incorrect wave summary')
            last_score=score
            pending=False
            events.append(result)
    require(events and not pending,'missing wave result')
    return '\n'.join(events)

def check(root):
    credits = []
    reference = None
    for case in ('phone', 'phone-vi', 'tall-vi', 'tall'):
        shots, rewards = sample(root/case/'device.log', 25)
        require([s[8] for s in shots[:2]] == ['Rainbow', 'Pumpkin'] and
                shots[-1][6:8] == ('Win', 'Pumpkin+Rainbow'), case+' acquisition or cast')
        require(len(rewards) == 1, case+' duplicate or absent victory')
        score, stars, coins, gems = map(int, rewards[0])
        require(score > 0 and stars == 3 and gems == 0, case+' rating or gems')
        log=(root/case/'device.log').read_text(errors='replace')
        series=re.findall(r'SCORE_STEP level=1 turn=(\d+) total=(\d+)',log)
        require([n for n,_ in series]==['1','2','3'] and int(series[-1][1])==score,case+' late scoring')
        if reference is None: reference=series
        require(series==reference,case+' replay score changed')
        # Default first clear + three stars, optionally the daily challenge.
        require(coins in ((30, 65) if not credits else (0,)), case+' reward drift')
        credits.append(coins)
    for mode, budget in [('Rescue',15), ('Precision',12), ('Boss',15), ('Endless',15)]:
        sample(root/'practice'/(mode+'.log'), budget, mode == 'Endless')
    return f'{21+len(SHOT.findall((root/"practice/Endless.log").read_text()))} Android shots, four level-1 victories, coin deltas {credits}, no gem awards, Endless wave transition.'


if __name__ == '__main__':
    print(check(Path(sys.argv[1])))

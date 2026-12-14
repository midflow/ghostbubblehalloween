"""Cross-check pre-launch contact predictions with independent runtime events."""
from pathlib import Path
import re
import sys
from CheckPhysicsReplay import require
from CheckWins import LEVELS

SHOT = re.compile(r'SHOT level=(\d+) seed=(\d+) seq=(\d+) color=(\d+) aim=\S+ cell=(-?\d+) before=(\w+) after=(\w+) left=(\d+) result=(\w+) cast=(\S+) earned=(\w+)')
PLAN = re.compile(r'CONTACT_PLAN level=(\d+) turn=(\d+) cell=(-?\d+) banks=(\d+) mask=([0-3])')


def check(log, seed, fps, levels=(41,32), scale=1, verify=False, attempts=1):
    lines = log.read_text(errors='replace').splitlines()
    events = iter(s for s in lines if s.startswith(('CONTACT_', 'WIN_PLAN ', 'WIN_STEP ', 'WIN_RUN ', 'SHOT level=', 'CAMPAIGN_SMOKE result=')))
    steps = []
    for level in levels:
        budget = 10 if level == 48 else 25
        opening = None
        for strategy in range(attempts):
            require(next(events,'') == f'CONTACT_CASE level={level} seed={seed} fps={fps} scale={scale} budget={budget}', f'{log} missing case {level}')
            previous = None
            for turn in range(1, budget+1):
                label = f'level={level} turn={turn}'
                selection = None if verify else next(events,'')
                plan = PLAN.fullmatch(next(events,''))
                require(plan and plan.group(1,2) == (str(level),str(turn)), label+' missing prediction')
                shot = SHOT.fullmatch(next(events,''))
                require(shot and shot.group(1,2,3) == (str(level),str(seed),str(turn)), label+' wrong launch')
                require(shot[5] == plan[3], f'{label} predicted={plan[3]} observed={shot[5]}')
                require(previous is None or previous == shot[6], label+' hash chain')
                previous = shot[7]
                step = next(events,'')
                require(step.startswith('WIN_STEP '+label+' '), label+' missing resolution')
                row = step.split()[-1].split(',')
                require(len(row)==12 and row[2]==plan[5] and row[6]==plan[4], label+' mask or banks')
                require([row[i] for i in (3,5,4,7,10,11)] == list(shot.group(4,5,6,7,8,9)), label+' runtime disagreement')
                require(int(row[10])==budget-turn and bin(int(row[2])).count('1')==sum(v!='None' for v in shot[10].split('+')), label+' budget or cast')
                if not verify:
                    require(selection.startswith(f'WIN_PLAN {label} angle={row[0]} cell={row[5]} value='), label+' changed plan')
                steps.append(step)
                if turn == 1:
                    if opening is None:
                        opening = shot[6]
                    require(opening == shot[6], label+' different opening')
                if shot[9] in ('Win','Lose'):
                    break
                require(shot[9]=='Ready', label+' bad phase')
            phase = shot[9]
            require(next(events,'') == f'WIN_RUN level={level} seed={seed} verify={verify} strategy={strategy} shots={turn}/{budget} result={phase}', label+' terminal')
            if phase=='Win':
                require(int(row[8])>=6, label+' objective')
                break
            require(phase=='Lose' and turn==budget and int(row[8])<6, label+' invalid loss')
        else:
            raise ValueError(label+' exhausted search without a win')
    require(list(events)==['CAMPAIGN_SMOKE result=0'] and log.with_suffix('.exit').read_text().strip()=='0', f'{log} incomplete or failed')
    return steps


def winning_steps(steps):
    winners = []
    attempt = []
    for step in steps:
        attempt.append(step)
        if step.endswith(',Win'):
            winners.extend(attempt)
            attempt = []
        elif step.endswith(',Lose'):
            attempt = []
    return winners


def matrix(folder, replay=False):
    replayed = 0
    count = 0
    for seed in (1729,42,2026):
        routes = {41: [], 32: []}
        for fps in (30,60,120):
            steps = check(folder/f's{seed}f{fps}.log',seed,fps,attempts=3)
            print(f'seed={seed} fps={fps} verified {len(steps)} contacts across 41 and 32')
            count += len(steps)
            if replay:
                observed = check(folder/'playback'/f's{seed}f{fps}.log',seed,fps,verify=True)
                winners = winning_steps(steps)
                require(observed==winners, f'{seed}/{fps} playback drift')
                replayed += len(observed)
                for level, runs in routes.items():
                    runs.append([s for s in observed if s.startswith(f'WIN_STEP level={level} ')])
        if replay:
            for level, runs in routes.items():
                first = next((n for n, rows in enumerate(zip(*runs),1) if len(set(rows))>1), None)
                print(f'seed={seed} level={level} winning lengths at 30/60/120 Hz: '
                      f'{[len(r) for r in runs]}, first differing step: {first}')
    if replay:
        print(f'{replayed} independently replayed winning shots.')
    print(f'{count} contacts including unsuccessful attempts, 18 wins, no contact or wall-count drift.')


if __name__ == '__main__':
    if len(sys.argv)==3 and sys.argv[1]=='--pinned':
        from CheckWins import check as check_wins
        path = Path(sys.argv[2])
        print(check_wins(path))
        print(len(check(path,1729,60,LEVELS,2,True)), 'pinned predictions matched')
    elif len(sys.argv)==3 and sys.argv[1]=='--replay':
        matrix(Path(sys.argv[2]),True)
    elif len(sys.argv)==2:
        matrix(Path(sys.argv[1]))
    else:
        a,b = (check(Path(p),1729,60,LEVELS,2,verify,1 if verify else 3) for p,verify in zip(sys.argv[1:3],(False,True)))
        require(winning_steps(a)==b, 'Discovery and independent replay differ')
        print(f'{len(a)} matching discovery predictions and {len(b)} independently replayed winning shots.')

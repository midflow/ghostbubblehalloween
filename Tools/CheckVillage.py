"""Compare all paired attempts including exhausted budgets and verify the complete replay."""
import csv
import io
import sys
from pathlib import Path
from statistics import median
from VillageStudy import LEVELS, SEEDS, POLICIES
from CampaignJourney import require
from ScoreParity import trace

def check(root):
    data = {}
    for phase in ('before', 'after', 'replay'):
        for policy in POLICIES:
            directory = root/phase/f'p{policy}'
            with (directory/'results.csv').open() as stream:
                rows = list(csv.DictReader(stream))
            require([(int(r['seed']), int(r['id'])) for r in rows] ==
                    [(seed, level) for seed in SEEDS for level in LEVELS], 'incomplete sample')
            for r in rows:
                seed, level = int(r['seed']), int(r['id'])
                key = (policy, seed, level)
                require(int(r['policy']) == policy and r['result'] in ('Win', 'Lose'), str(key))
                require(0 < int(r['shots']) <= int(r['budget']), 'illegal budget')
                data[(phase,) + key] = r
                if phase == 'replay':
                    require(data[('after',) + key] == r, 'result mismatch')
                    old = data[('before',) + key]
                    require(old['budget'] == r['budget'] and old['first'] == r['first'], 'budget or first star')
            for seed in SEEDS:
                log = directory/f'{seed}-1.txt'
                lines = log.read_text().splitlines()
                losses = sum(data[phase, policy, seed, level]['result']=='Lose' for level in LEVELS)
                require(int(log.with_suffix('.exit').read_text()) == int(losses>0), 'exit status')
                require(not any(x.startswith('CONTACT_DRIFT') for x in lines), 'drift')
                if phase == 'replay':
                    original = (root/'after'/directory.name/log.name).read_text().splitlines()
                    require(trace(lines) == trace(original), 'score drift')
                    steps = lambda xs: [s for s in xs if s.startswith('WIN_STEP ')]
                    require(steps(lines) == steps(original) and sum(int(data[phase,policy,seed,i]['shots'])
                            for i in LEVELS) == len(steps(lines)), 'step drift')
    out = io.StringIO()
    table = csv.writer(out, lineterminator='\n')
    table.writerow('level,budget,old_p0_median,new_p0_median,old_limited_losses,new_limited_losses,solved_seeds,three_star_seeds'.split(','))
    for level in LEVELS:
        def typical(phase):
            return median(int(data[phase,0,s,level]['shots']) for s in SEEDS)
        def lost(phase):
            return sum(data[phase,8,s,level]['result']=='Lose' for s in SEEDS)
        wins = [data['after',p,s,level] for s in SEEDS for p in (0,4) if data['after',p,s,level]['result']=='Win']
        solved = len({r['seed'] for r in wins})
        gold = len({r['seed'] for r in wins if int(r['score'])>=int(r['third'])})
        require(solved == len(SEEDS) and gold > 0, f'no proof of reachability {level}')
        table.writerow([level,wins[0]['budget'],typical('before'),typical('after'),lost('before'),lost('after'),solved,gold])
    return out.getvalue()

if __name__ == '__main__':
    print(check(Path(sys.argv[1])), end='')

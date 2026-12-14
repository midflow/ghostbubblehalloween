"""Verify runtime events independently of the Editor planner and its CSV writer."""
import math
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET
from CheckPhysicsReplay import SHOT, require, rows

LEVELS = (33, 41, 32, 38, 48, 53, 37)
KINDS = ('None', 'Pumpkin', 'Rocket', 'Thunder', 'Rainbow', 'Ghost', 'Inferno')
ORIGIN = re.compile(r'^WIN_AIM level=(\d+) turn=(\d+) origin=\(([^,]+), ([^)]+)\) rail=(\S+)$')


def check_route(events, level, trace, before, budget, goal):
    count = 0
    slots = [0, 0]
    for seq, row in enumerate(trace, 1):
        context = f'level {level} turn {seq}'
        angle, swap, mask, color, start, cell, banks, after, targets, inventory, left, phase = row
        require(start == before and int(left) == budget-seq, context+' state')
        require(swap in ('0','1') and int(mask) in range(4) and abs(int(angle)) <= 60, context+' input')
        require(phase == ('Win' if seq == len(trace) else 'Ready'), context+' result')
        require((int(targets) >= goal) == (phase == 'Win'), context+' objective')
        frame = ORIGIN.fullmatch(next(events,''))
        require(frame and frame.group(1,2) == (str(level),str(seq)), context+' origin')
        event = next(events,'')
        shot = SHOT.match(event)
        require(shot and shot.groups() == (str(level),str(seq),color,cell,start,after,left,phase), context+' SHOT')
        x, y = map(float, event.split(' aim=')[1].split()[0].split(','))
        actual = math.degrees(math.atan2(x-float(frame[3]),y-float(frame[4])))
        require(abs(actual-int(angle)) < .001, context+' angle')
        cast = []
        for i in range(2):
            if int(mask) & (1 << i):
                require(slots[i] != 0, context+' unearned cast')
                cast.append(slots[i])
                slots[i] = 0
        names = '+'.join(KINDS[v] for v in sorted(cast)+[0]*(2-len(cast)))
        require(f' cast={names} earned=' in event, context+' cast')
        earned = KINDS.index(event.split(' earned=')[1])
        if earned:
            require(not cast and 0 in slots, context+' grant')
            slots[slots.index(0)] = earned
        require(int(inventory) == slots[0]+16*slots[1], context+' slots')
        require(next(events,'') == f'WIN_STEP level={level} turn={seq} '+','.join(row), context+' resolution')
        before = after
        count += 1
    verdict = f'WIN_RUN level={level} seed=1729 verify=True strategy=0 shots={len(trace)}/{budget} result=Win'
    require(next(events,'') == verdict, verdict)
    return count


def check(log):
    require(log.with_suffix('.exit').read_text().strip() == '0', 'Unity exit')
    lines = log.read_text(errors='replace').splitlines()
    require(not any(s.startswith('WIN_PLAN ') for s in lines), 'Verifier replanned')
    events = iter(s for s in lines if s.startswith(('WIN_', 'SHOT level=', 'CAMPAIGN_SMOKE result=')))
    count = 0
    for level in LEVELS:
        board = ET.parse(f'Assets/SweetHalloween/Resources/Levels/{level}.txt')
        budget = int(board.find("./properties/property[@name='LMT']").get('value'))
        require(budget == (10 if level == 48 else 25), 'Changed budget')
        trace = rows(Path(f'Tools/Campaign/UnityWins/{level:03}-1729.csv'))
        require(0 < len(trace) <= budget, 'Invalid trace size')
        before = rows(Path(f'Tools/Campaign/PhysicsBaseline/{level:03}-effective-1729.csv'))[0][5]
        count += check_route(events,level,trace,before,budget,6)
    require(list(events) == ['CAMPAIGN_SMOKE result=0'], 'Incomplete run or extra shots')
    return f'Unity seed 1729 verified {len(LEVELS)} wins in {count} shots with original XML budgets.'


if __name__ == '__main__':
    print(check(Path(sys.argv[1])))

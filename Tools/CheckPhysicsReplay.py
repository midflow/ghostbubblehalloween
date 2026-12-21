"""Cross-check two independent Unity processes against pinned solver inputs."""
import csv
import math
import xml.etree.ElementTree as ET
from pathlib import Path
import re
import sys

LEVELS = (32, 38, 48, 53, 33, 37, 41)
SHOT = re.compile(r'^SHOT level=(\d+) seed=1729 seq=(\d+) color=(\d+) aim=\S+ cell=(-?\d+) before=(\w+) after=(\w+) left=(\d+) result=(\w+)')
PLAN = re.compile(r'^FORECAST level=(\d+) turn=(\d+) (.+)$')


def require(valid, reason):
    if not valid:
        raise ValueError(reason)


def rows(path):
    with path.open() as stream:
        return list(csv.reader(stream))


def check(plan_log, verify_log):
    require(plan_log.resolve() != verify_log.resolve(), "require two separate log files")
    expected = []
    budgets = {}
    angles = {}
    swaps = banks = 0
    for level in LEVELS:
        name = f'{level:03}-effective-1729.csv'
        xml = ET.parse(f'Assets/SweetHalloween/Resources/Levels/{level}.txt')
        budgets[level] = int(xml.find("./properties/property[@name='LMT']").get('value'))
        inputs = rows(Path('Tools/Campaign/ReplayInputs') / name)
        predictions = rows(Path('Builds/PhysicsReplay') / name)
        baseline = rows(Path('Tools/Campaign/PhysicsBaseline') / name)
        require(len(predictions) == len(baseline), f'forecast count changed on {level}')
        for index, (actual, frozen) in enumerate(zip(predictions, baseline), 1):
            require(actual == frozen, f'forecast changed on level {level} turn {index}: {actual} vs {frozen}')
        require([x[:2] for x in inputs] == [x[:2] for x in predictions], f'changed inputs on {level}')
        require(inputs[0][5] == predictions[0][5], f'wrong opening on {level}')
        for seq, row in enumerate(predictions, 1):
            require(len(row) == 9, name)
            if seq > 1:
                require(row[5] == predictions[seq-2][6], f'broken chain {level}/{seq}')
            angles[level,seq] = int(row[0])
            swaps += int(row[1])
            banks += int(row[4])
            expected.append((level, seq, row))
    require(len(expected) == 153, 'expected 153 shots')
    for log in (plan_log, verify_log):
        require(log.with_suffix('.exit').read_text().strip() == '0', str(log))
        events = []
        matched = []
        frame = None
        for line in log.read_text(errors='replace').splitlines():
            if line.startswith('UNITY_PARITY '):
                require(' result=equal ' in line, line)
                matched.append(int(line.split()[1].split('=')[1]))
            if line.startswith('TRACE_GEOMETRY '):
                require(frame is None, 'missing shot after geometry')
                frame = re.match(r'TRACE_GEOMETRY level=(\d+) turn=(\d+) origin=\(([^,]+), ([^)]+)\)', line)
                require(frame, 'missing launch position')
            plan = PLAN.match(line)
            if plan:
                require(log == plan_log, 'verifier must not predict')
                events.append(('plan', int(plan[1]), int(plan[2]), plan[3].split(',')))
            shot = SHOT.match(line)
            if shot:
                level, seq = int(shot[1]), int(shot[2])
                require(frame and frame.group(1,2) == shot.group(1,2), 'wrong launcher or shot order')
                require(int(shot[7]) == budgets[level]-seq, 'wrong remaining shots')
                x, y = map(float, line.split(' aim=')[1].split()[0].split(','))
                actual = math.degrees(math.atan2(x-float(frame[3]),y-float(frame[4])))
                # Launcher positions are logged to four decimals.
                require(abs(actual-angles[level,seq]) < .001, f'angle drift {level}/{seq}')
                frame = None
                events.append(('shot', int(shot[1]), int(shot[2]), list(shot.group(3,4,5,6,8))))
        require(frame is None, 'unresolved shot')
        require(matched == list(LEVELS), f'missing results {matched}')
        wanted = []
        for level, seq, row in expected:
            if log == plan_log:
                wanted.append(('plan', level, seq, row))
            wanted.append(('shot', level, seq, [row[i] for i in (2,3,5,6,8)]))
        require(events == wanted, f'forecast/order/runtime mismatch in {log}')
    print(f'{swaps} swaps and {banks} side-wall contacts.')
    print('Verified 153 pinned inputs and two sets of 153 live shots on seven boards at seed 1729.')


if __name__ == '__main__':
    check(Path(sys.argv[1]), Path(sys.argv[2]))

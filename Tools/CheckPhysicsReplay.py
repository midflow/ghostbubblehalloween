"""Cross-check two independent Unity processes against pinned solver inputs."""
import csv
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
    expected = []
    for level in LEVELS:
        name = f'{level:03}-effective-1729.csv'
        inputs = rows(Path('Tools/Campaign/ReplayInputs') / name)
        predictions = rows(Path('Builds/PhysicsReplay') / name)
        require([x[:2] for x in inputs] == [x[:2] for x in predictions], f'changed inputs on {level}')
        require(inputs[0][5] == predictions[0][5], f'wrong opening on {level}')
        for seq, row in enumerate(predictions, 1):
            require(len(row) == 9, name)
            if seq > 1:
                require(row[5] == predictions[seq-2][6], f'broken chain {level}/{seq}')
            expected.append((level, seq, row))
    require(len(expected) == 153, 'expected 153 shots')
    for log in (plan_log, verify_log):
        require(log.with_suffix('.exit').read_text().strip() == '0', str(log))
        events = []
        matched = []
        for line in log.read_text(errors='replace').splitlines():
            if line.startswith('UNITY_PARITY '):
                require(' result=equal ' in line, line)
                matched.append(int(line.split()[1].split('=')[1]))
            plan = PLAN.match(line)
            if plan:
                require(log == plan_log, 'verifier must not predict')
                events.append(('plan', int(plan[1]), int(plan[2]), plan[3].split(',')))
            shot = SHOT.match(line)
            if shot:
                events.append(('shot', int(shot[1]), int(shot[2]), list(shot.group(3,4,5,6,8))))
        require(matched == list(LEVELS), f'missing results {matched}')
        wanted = []
        for level, seq, row in expected:
            if log == plan_log:
                wanted.append(('plan', level, seq, row))
            wanted.append(('shot', level, seq, [row[i] for i in (2,3,5,6,8)]))
        require(events == wanted, f'forecast/order/runtime mismatch in {log}')
    print('Verified 153 pinned inputs and two sets of 153 live shots on seven boards at seed 1729.')


if __name__ == '__main__':
    check(Path(sys.argv[1]), Path(sys.argv[2]))

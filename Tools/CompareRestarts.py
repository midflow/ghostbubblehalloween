"""Compare only the first three complete minutes of paired Rescue 17 captures.
Keep ReviewRescueSoak as the separate 20-minute endurance gate.
"""
from pathlib import Path
import re
import statistics
import sys

from MeasureAndroidPlay import require, summarize, window
from ReviewRescueSoak import check_turns


def probe(root):
    windows = (root / 'windows.txt').read_text().splitlines()[:3]
    require(len(windows) == 3, 'three full minutes required')
    frames = list(map(int, (root / 'frames-ns.txt').read_text().splitlines()))
    events = [line.split(' ', 1) for line in (root / 'timeline.txt').read_text().splitlines()]
    selected = [s for n, s in events if 1 <= int(n) <= 3]
    shots = check_turns(selected)
    sizes = {re.search(r'render=(\d+x\d+)', s)[1] for s in selected if s.startswith('GB_PERF scene=game ')}
    require(len(sizes) == 1, 'ambiguous resolution')
    require(frames[0] == 0 and shots >= 12, 'missing start or too few shots')
    start = 0
    for i, row in enumerate(windows, 1):
        count = sum(s.startswith('SHOT ') for n, s in events if int(n) == i)
        end = start + int(re.search(r'frames=(\d+)', row)[1]) - 1
        require(count > 0 and end < len(frames), 'empty or truncated minute')
        require(row == f'minute={i} shots={count} ' + window(frames[start:end+1]), 'timing mismatch')
        start = end
    samples = []
    categories = {k: [] for k in ('Java Heap', 'Native Heap', 'Code', 'Graphics', 'Private Other')}
    for t in range(15, 181, 15):
        data = (root / f'pss-{t:04d}.txt').read_text()
        samples.append(int(re.search(r'TOTAL PSS:\s+(\d+)', data)[1]) / 1024)
        for label, values in categories.items():
            match = re.search(rf'^{label}:\s+(\d+)', data, re.MULTILINE)
            require(match is not None, f'missing {label} at {t}s')
            values.append(int(match[1]) / 1024)
    size = sizes.pop()
    print(f'{size} shots={shots} completed_triples={shots//3}', summarize(frames[:start+1]))
    print(f'PSS MiB median={statistics.median(samples):.2f} max={max(samples):.2f} '
          f'within300={sum(x <= 300 for x in samples)}/12')
    print('PSS component medians MiB', ', '.join(
        f'{label}={statistics.median(values):.2f}' for label, values in categories.items()))
    launches = [s for s in selected if s.startswith('GB_LAUNCH ')]
    require(len(launches) == sum(s.startswith('GB_BRIEF ') for s in selected), 'missing launch')
    require(len(set(launches)) == 1, 'inconsistent launch geometry')
    return size, launches[0]


if __name__ == '__main__':
    before, after = map(Path, sys.argv[1:])
    a, b = probe(before), probe(after)
    require(a == b, 'different resolution, launch geometry or seed')

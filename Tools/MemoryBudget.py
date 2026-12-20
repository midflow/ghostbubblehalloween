"""Evaluate fixed PSS budgets on archived Rescue captures. No device access.
Sensitivity cases hold all other counters constant. They are not measured savings.
"""
from pathlib import Path
import re
from statistics import median
import sys

from MeasureAndroidPlay import require, window
from ReviewRescueSoak import check_turns

from PlayIntegration.PssPolicy import GAMEPLAY_MIB

BUDGET = GAMEPLAY_MIB * 1024


def counters(text):
    values = []
    for label in ('TOTAL PSS', 'Graphics', 'Code', 'TOTAL SWAP PSS'):
        matches = re.findall(r'(?<!\w)' + label + r':\s*(\d+)', text)
        require(len(matches) == 1, 'missing or ambiguous ' + label)
        values.append(int(matches[0]))
    require(max(values[1:]) <= values[0] and values[0] > 0, 'invalid counters')
    return values


def budget(root):
    windows = (root/'windows.txt').read_text().splitlines()
    require(0 < len(windows) <= 20, 'invalid window count')
    frames = list(map(int, (root/'frames-ns.txt').read_text().splitlines()))
    events = [s.split(' ', 1) for s in (root/'timeline.txt').read_text().splitlines()]
    selected = [s for n, s in events if 1 <= int(n) <= len(windows)]
    shots = check_turns(selected)
    render = {s.split()[2] for s in selected if s.startswith('GB_PERF scene=game ')}
    require(len(render) == 1, 'missing or changing render size')
    start = 0
    for i, line in enumerate(windows, 1):
        count = sum(int(n) == i and s.startswith('SHOT ') for n, s in events)
        end = start + int(re.search(r'frames=(\d+)', line)[1]) - 1
        require(count and end < len(frames) and line == f'minute={i} shots={count} ' +
                window(frames[start:end+1]), 'incomplete or inconsistent timing')
        start = end
    rows = [counters((root/f'pss-{t:04d}.txt').read_text())
            for t in range(15, len(windows)*60+1, 15)]
    pss, graphics, code, swap = zip(*rows)
    # Subtract in each observation before taking the median.
    cases = [min(pss), median(pss), max(pss), median(graphics), median(code), median(swap),
             median(p-c for p,g,c,s in rows), median(p-g/2 for p,g,c,s in rows),
             median(p-BUDGET for p in pss)]
    print(root, render.pop(), len(windows), shots, len(rows), sum(p <= BUDGET for p in pss),
          *(f'{x/1024:.2f}' for x in cases))


if __name__ == '__main__':
    print('capture render minutes shots samples within300 min median max graphics code swap zeroCode halfGraphics gap_MiB')
    for path in sys.argv[1:]:
        budget(Path(path))

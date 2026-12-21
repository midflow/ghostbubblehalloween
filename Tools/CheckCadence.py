"""Verify the same frozen inputs, launch geometry and live results at all cadences."""
import math
from pathlib import Path
import sys
import xml.etree.ElementTree as ET
from CheckContacts import check, require
from CheckWins import ORIGIN

FIXTURES = Path('Tools/Campaign/CadenceInputs')


def run(folder):
    total = 0
    for seed in (1729, 42, 2026):
        expected = []
        for level in (41, 32):
            xml = ET.parse(f'Assets/SweetHalloween/Resources/Levels/{level}.txt')
            budget = int(xml.find("./properties/property[@name='LMT']").get("value"))
            rows = (FIXTURES/f'{level:03}-{seed}.csv').read_text().splitlines()
            require(budget == 25 and 0 < len(rows) <= budget, 'Budget or route size changed')
            for turn, row in enumerate(rows, 1):
                expected.append(f'WIN_STEP level={level} turn={turn} {row}')
        reference = None
        reference_events = None
        for fps in (30, 60, 120):
            path = folder/f's{seed}f{fps}.log'
            observed = check(path,seed,fps,verify=True)
            require(observed == expected, f'{path} changed route or result')
            lines = path.read_text(errors='replace').splitlines()
            from ScoreParity import trace
            require(len(trace(lines))==len(expected),'score coverage')
            frames = [ORIGIN.fullmatch(s) for s in lines if s.startswith('WIN_AIM ')]
            shots = [s for s in lines if s.startswith('SHOT level=')]
            require(len(frames)==len(shots)==len(expected), 'Missing launch')
            for frame, shot, step in zip(frames,shots,expected):
                require(frame and step.startswith(f'WIN_STEP level={frame[1]} turn={frame[2]} '), 'Misordered aim')
                x,y = map(float,shot.split(' aim=')[1].split()[0].split(','))
                angle = math.degrees(math.atan2(x-float(frame[3]),y-float(frame[4])))
                require(abs(angle-int(step.split()[-1].split(',')[0])) < .001, 'Changed aim')
            geometry = [tuple(map(float,f.group(3,4,5))) for f in frames]
            if reference is None:
                reference = geometry
            for frame, coords, baseline in zip(frames,geometry,reference):
                require(all(abs(a-b) < .00011 for a,b in zip(coords,baseline)),
                        f'{path} level {frame[1]} turn {frame[2]} geometry {coords} vs {baseline}')
            # Include actual cast names and earned inventory, not just slot counts.
            events = [s for s in lines if s.startswith(('WIN_AIM ', 'CONTACT_PLAN ', 'SCORE_STEP ', 'SHOT level=', 'WIN_STEP '))]
            if reference_events is None:
                reference_events = events
            require(events == reference_events, f'{path} changed runtime events across cadences')
            total += len(expected)
            print(f'seed={seed} fps={fps} matched {len(expected)} frozen inputs, contacts and outcomes')
    return f'{total} shots, six unique routes, 18 wins with unchanged budgets.'


if __name__ == '__main__':
    print(run(Path(sys.argv[1])))

"""Validate the dedicated controlled inventory fixtures separately from earned wins."""
from pathlib import Path
import sys
from CheckPhysicsReplay import require, SHOT
from CheckWins import KINDS


def check(log):
    require(log.with_suffix('.exit').read_text().strip() == '0', 'Cast batch failed')
    lines = log.read_text(errors='replace').splitlines()
    events = iter(s for s in lines if s.startswith(('UNITY_CAST ', 'SHOT level=', 'CAMPAIGN_SMOKE result=')))
    cases = [(name, other) for i, name in enumerate(KINDS[1:], 1) for other in ('None', *KINDS[i:])]
    for index, (first, second) in enumerate(cases):
        pair = first+'+'+second
        level, left = ('70','32') if index % 2 else ('56','28')
        shot = next(events, '')
        result = SHOT.match(shot)
        require(result and result.group(1,2,7) == (level,'1',left), 'Incorrect fixture '+pair)
        require(result[5] != result[6] and int(result[4]) >= 0, 'No impact '+pair)
        require(shot.endswith(' cast='+pair+' earned=None'), 'Wrong cast '+pair)
        receipt = f'UNITY_CAST level={level} pair={pair} target={result[4]} pulse=clean'
        require(next(events,'') == receipt, receipt)
    require(list(events) == ['CAMPAIGN_SMOKE result=0'], 'Incomplete or duplicate cast batch')
    return 'Six singles and 21 pairs verified on alternating levels 56/70 with controlled slots, live impact and pulse cleanup.'


if __name__ == '__main__':
    print(check(Path(sys.argv[1])))

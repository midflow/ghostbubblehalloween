"""Replay the no-aid, no-swap Survival-flood trace. Accept raw or filtered logcat."""
import re
import sys
from pathlib import Path

from CheckAmmo import verify as verify_ammo
from CheckPhysicsReplay import require


def verify(text):
    shots = verify_ammo(text)
    turns = dry = rows = pairs = cuts = 0
    pending = None
    end = None
    roof = None
    earliest_timer = 0
    last = -1
    for event, payload in re.findall(r'\bGB_(SURGE|ROOF|DROP|END) ([^\r\n]+)', text):
        require(end is None, 'events after terminal')
        data = dict(item.split('=', 1) for item in payload.split() if '=' in item)
        if event == 'ROOF':
            require(roof is None and data['added']=='11' and data['detached']=='0', 'invalid roof')
            require(data['shifted']==str(rows%2==0),'roof parity')
            roof=int(data['moved'])
            continue
        if event == 'SURGE':
            require(pending is None, 'incomplete surge before next shot')
            turns += 1
            fallen = int(data['fallen'])
            require(int(data['seq']) == turns and fallen >= 0, 'resolution order')
            cuts += int(fallen > 0)
            feed = fallen == 0 and dry == 1
            dry = 0 if fallen or feed else 1
            require(int(data['dry']) == dry and data['feed'] == str(feed), 'dry counter drift')
            if feed:
                pending = (rows, int(data['occupied']), None)
            continue
        tick = int(data['tick'])
        require(tick >= last, 'clock reversed')
        if event == 'END':
            require(data['mode'] == 'Survival' and data['reason'] == 'line', 'expected overflow')
            require(int(data['stage']) == 1 + rows // 2, 'terminal wave')
            # The line may be crossed on the first step of a pair.
            require(pending is None or pending[2] == tick, 'missing terminal descent')
            end = tick
            continue
        require(roof is not None and int(data['occupied'])==roof+11, 'feed occupancy')
        roof=None
        rows += 1
        require(int(data['rows']) == rows and int(data['wave']) == 1 + rows // 2, 'row parity')
        if pending is None:
            require(tick >= earliest_timer, 'extra timer step during recovery')
        else:
            start, occupied, first = pending
            require(int(data['occupied']) == occupied + 11 * (rows - start), 'feed occupancy')
            if first is None:
                pending = (start, occupied, tick)
            else:
                require(first == tick, 'split surge')
                pairs += 1
                pending = None
                earliest_timer = tick + 40
        last = tick
    require(end is not None and turns == shots and pairs > 0, 'incomplete flood trace')
    return f'shots={shots} cuts={cuts} complete_pairs={pairs} rows={rows} overflow_tick={end}'


if __name__ == '__main__':
    print(verify(Path(sys.argv[1]).read_text()))

"""Validate the full Rescue 17 control sequence including the post-sampling tail."""
from pathlib import Path
import sys

from MeasureAndroidPlay import require
from ReviewRescueSoak import check_turns


def verify(lines):
    shots = check_turns(lines)
    events = [s for s in lines if s.startswith(('GB_TAP scene=game ', 'GB_RESTART ', 'GB_BRIEF ', 'SHOT '))]
    brief = 'GB_BRIEF mode=Rescue level=62 opening=True shots=15'
    restart = ['GB_TAP scene=game label=Pause paused=False',
               'GB_TAP scene=game label=Restart paused=True',
               'GB_TAP scene=game label=Restart paused=True',
               'GB_RESTART reused grid']
    require(shots == 21 and len(events) == 4 + 6 * 8, 'incomplete six-restart session')
    for index in range(7):
        start = index * 8
        require(events[start] == brief, f'wrong opening {index}')
        if index:
            require(events[start-4:start] == restart, f'bad restart controls {index}')
            require(events[start+1:start+4] == events[1:4], f'changed replay {index}')
    print('6 Pause restarts, 21 matching shots including ammo, rewards and hashes')


if __name__ == '__main__':
    verify(Path(sys.argv[1]).read_text().splitlines())

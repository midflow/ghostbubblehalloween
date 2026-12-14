"""Compare planned contacts, live discovery steps and pinned independent wins."""
from pathlib import Path
import re
import sys
from CheckWins import check, require


def compare(search, playback):
    print(check(playback))
    require(search.with_suffix('.exit').read_text().strip() == '0', 'Discovery failed')
    events = search.read_text(errors='replace').splitlines()
    actual = [s for s in events if s.startswith('WIN_STEP ')]
    expected = [s for s in playback.read_text(errors='replace').splitlines() if s.startswith('WIN_STEP ')]
    require(actual == expected, 'Discovery and verification differ')
    plans = [s for s in events if s.startswith('WIN_PLAN ')]
    require(len(plans) == len(actual), 'Incomplete planning evidence')
    differences = []
    for plan, step in zip(plans, actual):
        request = re.fullmatch(r'WIN_PLAN (level=\d+ turn=\d+) angle=(-?\d+) cell=(-?\d+) value=\S+', plan)
        require(request and step.startswith(f'WIN_STEP {request[1]} {request[2]},'), 'Changed plan')
        cell = step.split(',')[5]
        if cell != request[3]:
            differences.append(f'{request[1]} predicted={request[3]} observed={cell}')
    print(f'{len(actual)} replayed transitions matched discovery. '
          f'{len(actual)-len(differences)}/{len(actual)} proposed cells matched live contacts.')
    for difference in differences:
        print(difference)
    require(not differences, "Contact predictions diverged")


if __name__ == '__main__':
    compare(Path(sys.argv[1]), Path(sys.argv[2]))

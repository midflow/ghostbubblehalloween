"""Paired Unity trials on the same XML budgets. Run each phase in a new output directory."""
from pathlib import Path
import sys
from StarTrials import run

LEVELS = [3, 4, 6, 7, 8, 10, 11, 14, 15]
SEEDS = [1729, 42, 2026, 1337, 314159, 73, 139, 283, 29]
POLICIES = [0, 4, 8]

if __name__ == '__main__':
    root, phase, policy = sys.argv[1:]
    if phase not in ('before', 'after', 'replay'):
        raise ValueError(phase)
    root = Path(root).resolve()
    folder = 'p' + policy
    reference = root/'after'/folder if phase == 'replay' else None
    run(root/phase/folder, int(policy), SEEDS, reference, LEVELS, previous_layout=phase == 'before')

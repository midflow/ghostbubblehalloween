"""Reject contact regressions even when the board hash and final Win still match."""
from pathlib import Path
import sys
import tempfile
from CheckContacts import LEVELS, check

log = Path(sys.argv[1])
check(log,1729,60,LEVELS,2,True)
original = log.read_text(errors='replace')
with tempfile.TemporaryDirectory(dir='Builds') as temp:
    path = Path(temp)/'audit.log'
    path.with_suffix('.exit').write_text('0')
    for old, new in [
        ('CONTACT_PLAN level=41 turn=10 cell=30 ', 'CONTACT_PLAN level=41 turn=10 cell=31 '),
        ('CONTACT_PLAN level=32 turn=11 cell=169 ', 'CONTACT_PLAN level=32 turn=11 cell=180 '),
        ('banks=1 mask=', 'banks=0 mask='),
        ('seed=1729 fps=60', 'seed=42 fps=60'),
        ('fps=60 scale=2', 'fps=30 scale=2'),
        ('CONTACT_PLAN level=33', 'MISSING level=33'),
    ]:
        if old not in original:
            raise AssertionError(old)
        path.write_text(original.replace(old,new,1))
        try:
            check(path,1729,60,LEVELS,2,True)
        except ValueError:
            continue
        raise AssertionError(new)
print('Rejected both historical contact errors, wrong banks, seed, cadence and missing prediction.')


def check_failed_attempts(source):
    # A later win must never conceal a bad contact or a new board in an earlier branch.
    lines = source.read_text(errors='replace').splitlines()
    check(source,2026,30,attempts=3)
    first = lines.index('CONTACT_CASE level=32 seed=2026 fps=30 scale=1 budget=25')
    end = next(i for i in range(first,len(lines)) if lines[i].startswith('WIN_RUN ') and lines[i].endswith('result=Lose'))
    with tempfile.TemporaryDirectory(dir='Builds') as temp:
        test = Path(temp)/'matrix.log'
        test.with_suffix('.exit').write_text('0')
        for prefix, marker, value in [('CONTACT_PLAN ', 'cell=', 'cell=99'),
                                      ('WIN_RUN ', 'shots=25/25', 'shots=25/26'),
                                      ('WIN_STEP ', 'turn=1 ', 'turn=9 ')]:
            index = next(i for i in range(first,end+1) if lines[i].startswith(prefix))
            changed = lines.copy()
            changed[index] = changed[index].replace(marker,value,1)
            test.write_text('\n'.join(changed))
            try:
                check(test,2026,30,attempts=3)
            except ValueError:
                continue
            raise AssertionError(marker)
    print('Rejected corrupted prediction, budget and turn on an unsuccessful search attempt.')


if len(sys.argv)==3:
    check_failed_attempts(Path(sys.argv[2]))

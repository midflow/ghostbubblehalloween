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

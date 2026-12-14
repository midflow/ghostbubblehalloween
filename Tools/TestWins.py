"""Exercise the verifier against mutations of actual Unity output."""
from pathlib import Path
import tempfile
from CheckWins import check

source = Path('Builds/Program/wins.log')
print(check(source))
original = source.read_text(errors='replace')
with tempfile.TemporaryDirectory(dir='Builds') as tmp:
    output = Path(tmp)/'wins.log'
    output.with_suffix('.exit').write_text('0')
    for marker, replacement in [
        ('cell=213 before=', 'cell=214 before='),
        ('seq=1 color=', 'seq=2 color='),
        ('after=C760C7C3', 'after=DEADBEEF'),
        ('earned=Inferno', 'earned=None'),
        ('cast=Inferno+None', 'cast=Thunder+None'),
        ('WIN_STEP level=33', 'MISSING level=33'),
        ('aim=-3.', 'aim=-2.'),
        ('left=24 result=', 'left=23 result='),
        ('result=Win', 'result=Ready'),
        ('verify=True', 'verify=False'),
        ('WIN_AIM level=33', 'WIN_PLAN level=33'),
    ]:
        changed = original.replace(marker, replacement, 1)
        if changed == original:
            raise AssertionError('Missing test marker '+marker)
        output.write_text(changed)
        try:
            check(output)
        except ValueError:
            continue
        raise AssertionError(marker)
print('Rejected 11 corruptions including budget, unearned inventory, replanning and false win.')

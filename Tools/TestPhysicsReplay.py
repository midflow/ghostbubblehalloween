"""Negative cases using copies of the two real batch logs."""
from pathlib import Path
import tempfile
from CheckPhysicsReplay import check
plan=Path('Builds/Program/forecast.log')
verify=Path('Builds/Program/verify.log')
check(plan,verify)
with tempfile.TemporaryDirectory(dir='Builds') as tmp:
    output=Path(tmp)/'modified.log'
    output.with_suffix('.exit').write_text('0')
    original=verify.read_text(errors='replace')
    for marker, replacement in [
        ('cell=333 before=', 'cell=334 before='),
        ('seq=1 color=', 'seq=2 color='),
        ('after=E551E734','after=DEADBEEF'),
        ('result=equal','result=resolution'),
        ('SHOT level=32','MISSING level=32'),
        ('aim=-1.','aim=-2.'),
        ('left=24 result=', 'left=23 result='),
    ]:
        changed=original.replace(marker,replacement,1)
        if changed == original:
            raise AssertionError('Missing test marker '+marker)
        output.write_text(changed)
        try: check(plan,output)
        except ValueError: continue
        raise AssertionError(marker)
print('Rejected altered cell, sequence number, hash, verdict, missing shot, angle and shot budget.')

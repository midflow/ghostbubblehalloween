"""Ensure cross-cadence checks reject mutations even with a terminal Win."""
import contextlib
import io
from pathlib import Path
import shutil
import sys
import tempfile
from CheckCadence import run

source = Path(sys.argv[1])
print(run(source))
with tempfile.TemporaryDirectory(dir='Builds') as tmp:
    folder = Path(tmp)
    for seed in (1729,42,2026):
        for fps in (30,60,120):
            for suffix in ('log','exit'):
                file = source/f's{seed}f{fps}.{suffix}'
                shutil.copyfile(file,folder/file.name)
    path = folder/'s1729f60.log'
    original = path.read_text(errors='replace')
    for marker, replacement in [
        ('SCORE_STEP level=41 turn=1 total=', 'SCORE_STEP level=41 turn=1 total=9'),
        ('rail=6.2769', 'rail=6.2488'),
        ('origin=(0.0300,', 'origin=(0.0400,'),
        ('WIN_STEP level=41 turn=9 31,0,','WIN_STEP level=41 turn=9 31,1,'),
        ('cell=41 before=8894AD19','cell=53 before=8894AD19'),
        ('seq=9 color=2 aim=', 'seq=9 color=2 aim=9'),
        ('fps=60 scale=1', 'fps=30 scale=1'),
        ('left=16 result=', 'left=17 result='),
        ('earned=Inferno', 'earned=None'),
        ('WIN_AIM level=41', 'WIN_PLAN level=41'),
    ]:
        changed = original.replace(marker,replacement,1)
        if changed == original:
            raise AssertionError('Missing mutation marker '+marker)
        path.write_text(changed)
        try:
            with contextlib.redirect_stdout(io.StringIO()):
                run(folder)
        except ValueError:
            continue
        raise AssertionError('Accepted '+marker)
print('Rejected changed score, rail, origin, swap, contact, angle, cadence, budget, award and replanning.')

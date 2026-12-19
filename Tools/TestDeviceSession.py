"""Negative checks against temporary copies of the isolated Android logs."""
from pathlib import Path
import sys
import tempfile
from CheckDeviceSession import check

root = Path(sys.argv[1])
print(check(root))
with tempfile.TemporaryDirectory(dir='Builds') as tmp:
    copy = Path(tmp)
    for name in ('phone', 'phone-vi', 'tall-vi', 'tall', 'practice'):
        (copy/name).mkdir()
        for path in (root/name).glob('*.log'):
            (copy/name/path.name).write_bytes(path.read_bytes())
    check(copy)
    for file, marker, value in [
        ('tall/device.log', 'SCORE_STEP level=1 turn=2 total=', 'SCORE_STEP level=1 turn=2 total=9'),
        ('phone-vi/device.log', 'coins=0', 'coins=65'),
        ('tall-vi/device.log', 'gems=0', 'gems=5'),
        ('tall/device.log', 'earned=Rainbow', 'earned=None'),
        ('phone/device.log', 'seq=2 color=', 'seq=1 color='),
        ('practice/Endless.log', 'result=Win', 'result=Ready'),
        ('practice/Precision.log', 'left=9 result=', 'left=8 result='),
        ('practice/Boss.log', 'before=', 'before=0'),
        ('practice/Rescue.log', 'SHOT level=', 'ANR in '),
    ]:
        path = copy/file
        original = path.read_text(errors='replace')
        changed = original.replace(marker, value)
        if changed == original:
            raise AssertionError(marker)
        path.write_text(changed)
        try:
            check(copy)
        except ValueError:
            path.write_text(original)
            continue
        raise AssertionError(file)
print('Rejected nine device log mutations including duplicate currency and missing wave transition.')

from CheckDeviceSession import wave_results
first='SHOT level=1 result=Win cast=None\nGB_WAVE_CLEAR wave=1 count=22 target=12 score=1360\n'
second='SHOT level=3 result=Win cast=None\nGB_WAVE_CLEAR wave=2 count=18 target=14 score=3710\n'
assert len(wave_results(first+second).splitlines())==2
for invalid in [first+first,first.replace('count=22','count=2'),first.splitlines()[0]+'\n'+second,
                first+second.replace('score=3710','score=0'),first+second.splitlines()[0]]:
    try: wave_results(invalid)
    except ValueError: continue
    raise AssertionError('Invalid wave accepted')
print('Rejected five corrupt wave summaries.')

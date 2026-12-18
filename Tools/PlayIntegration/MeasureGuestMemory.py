"""Sample one foreground Android Guest process during manual sample-ad previews."""
import argparse
import csv
import os
from pathlib import Path
import re
import subprocess
import time

from CheckClient import PACKAGE

COLUMNS = ['TOTAL PSS', 'Graphics', 'Java Heap', 'Native Heap', 'Code', 'Private Other', 'TOTAL SWAP PSS']


def read_memory(text, columns=COLUMNS):
    values = []
    for key in columns:
        matches = re.findall(r'(?<!\w)' + re.escape(key) + r':\s*(\d+)', text)
        if len(matches) != 1:
            raise ValueError('missing or ambiguous ' + key)
        values.append(int(matches[0]))
    return values


def shell(target, *args):
    return subprocess.check_output([Path(os.environ['ANDROID_HOME'])/'platform-tools/adb',
                                    *target, 'shell', *args], timeout=10, text=True).strip()


def sample(output, seconds, gbqa=False):
    target = ['-s', 'emulator-5582'] if gbqa else ['-d']
    if gbqa and shell(target, 'getprop', 'ro.boot.qemu.avd_name') != 'GBQA':
        raise RuntimeError('expected isolated GBQA')
    pid = shell(target, 'pidof', PACKAGE)
    if not pid.isdigit():
        raise RuntimeError('expected one guest process')
    with output.open('x', newline='') as out:
        writer = csv.writer(out)
        writer.writerow(['elapsed_ms'] + [name.replace(' ', '_').lower() + '_kib' for name in COLUMNS])
        start = time.monotonic()
        samples = []
        while time.monotonic() - start < seconds:
            if PACKAGE + '/' not in shell(target, 'dumpsys window | grep mCurrentFocus'):
                raise RuntimeError('game not focused')
            values = read_memory(shell(target, 'dumpsys', 'meminfo', pid))
            if shell(target, 'pidof', PACKAGE) != pid:
                raise RuntimeError('guest process changed')
            writer.writerow([round((time.monotonic()-start)*1000), *values])
            out.flush()
            samples.append(values)
            time.sleep(max(0, start + len(samples) - time.monotonic()))
    peak = max(samples, key=lambda row: row[0])
    print(f'{output.name} samples={len(samples)} max_sample_mib={peak[0]/1024:.2f} '
          f'graphics_at_max_mib={peak[1]/1024:.2f} last_mib={samples[-1][0]/1024:.2f}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('output', type=Path)
    parser.add_argument('--seconds', type=int, default=10)
    parser.add_argument('--gbqa', action='store_true', help='use isolated emulator-5582 instead of USB')
    args = parser.parse_args()
    if not 1 <= args.seconds <= 180:
        parser.error('expected 1 to 180 seconds')
    sample(args.output, args.seconds, args.gbqa)

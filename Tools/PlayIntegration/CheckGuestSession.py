"""Check a physical Guest QA capture without uploading personal device logs."""
import csv
import hashlib
import statistics
from pathlib import Path
import re
import sys


def require(ok, name):
    if not ok:
        raise ValueError(name)


def check_lifecycle(ads):
    events = ('label=Enable samples ', 'banner requested', 'label=Full screen ',
              'banner released', 'interstitial requested', 'interstitial shown',
              'interstitial closed', 'label=Video ', 'video earned', 'label=Turn off ')
    actual = [event for line in ads for event in events if event in line]
    require(actual == list(events), 'unexpected ad request, overlap or release order')


def review_trace(path):
    """Three seconds of baseline, then one explicit preview in a foreground process."""
    with path.open(newline='') as source:
        rows = [(int(r['elapsed_ms']), int(r['total_pss_kib']), int(r['graphics_kib']))
                for r in csv.DictReader(source)]
    require(len(rows) >= 5 and 0 <= rows[0][0] < 1000, 'short or delayed memory trace')
    require(all(0 < b[0]-a[0] <= 2000 for a, b in zip(rows, rows[1:])), 'memory sample gap')
    require(all(p > 0 and g >= 0 for _, p, g in rows), 'invalid memory counter')
    before = [r for r in rows if r[0] < 3000]
    require(len(before) == 3, 'expected three pre-tap samples')
    elapsed, pss, graphics = max(rows[3:], key=lambda r: r[1])
    base = statistics.median(r[1] for r in before)
    base_graphics = statistics.median(r[2] for r in before)
    return (f'{path.stem} samples={len(rows)} at_ms={elapsed} baseline_mib={base/1024:.2f} '
            f'max_sample_mib={pss/1024:.2f} delta_mib={(pss-base)/1024:+.2f} '
            f'graphics_at_max_mib={graphics/1024:.2f} graphics_delta_mib={(graphics-base_graphics)/1024:+.2f}')


def verify(root):
    digest = hashlib.sha256((root/'guest.apk').read_bytes()).hexdigest()
    require(digest == (root/'installed2.txt').read_text().strip(), 'installed package mismatch')
    ads = (root/'ads.txt').read_text().splitlines()
    cold = (root/'return.txt').read_text().splitlines()
    profiles = [[line for line in session if line.startswith('GB_PROFILE action=load ')]
                for session in (ads, cold)]
    require(len(profiles[0]) == 1 and profiles[0] == profiles[1], 'guest profile changed')
    require(any('Ghost Rescue • 17/30' in line for line in cold), 'missing Rescue unlock')
    check_lifecycle(ads)
    cursor = iter(ads)
    for tag in ('GB_STORE default=GooglePlay requested=GooglePlay', 'GB_STORE connected=GooglePlay',
                'label=Enable samples ', 'interstitial shown', 'interstitial closed',
                'video earned', 'GB_VIDEO preview=true earned=True tickets=1',
                'label=Turn off ', 'GB_PROFILE_PANEL records=6', 'GB_BADGES group=0'):
        require(any(tag in line for line in cursor), tag)
    require(sum('GB_VIDEO ' in line for line in ads) == 1, 'unexpected reward callback count')
    print('Installed Guest verified, Play connection, interstitial, isolated reward and guest restore')
    print('Catalog unavailable' if 'GB_STORE products=unavailable' in ads else 'Inspect Play catalog')
    for key in ('entry', 'catalog', 'banner-new', 'video', 'after-video', 'after-off'):
        data = (root/(key+'-pss.txt')).read_text()
        match = re.search(r'TOTAL PSS:\s+(\d+)', data)
        require(match, key)
        print(key, round(int(match[1])/1024, 2), 'MiB PSS')
    traces = [root/(key+'.csv') for key in ('banner', 'full', 'video')]
    if any(path.exists() for path in traces):
        for path in traces:
            print(review_trace(path))
    print('Live transactions and PGS authentication NOT_RUN')


if __name__ == '__main__':
    verify(Path(sys.argv[1]))

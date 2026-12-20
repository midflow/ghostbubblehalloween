"""Validate paired GBQA trials and print observations. No automated leak verdict."""
import argparse
import csv
from pathlib import Path
from AdIsolation import FIELDS, require


def timeline(arm, version):
    long = (0, 30, 60, 120)
    for phase in ['before', 'consented' if version == 6 else 'initialized']:
        for mark in long:
            yield phase, 0, mark
    for cycle in range(1, 11):
        for mark in long if cycle == 1 else (0,):
            yield ('visible' if arm == 'banner' else 'idle'), cycle, mark
        for mark in long if cycle in (1, 10) else (0,):
            yield 'off', cycle, mark


def validate_events(log, arm, version):
    steps = [line.split('GB_SAMPLE: ')[1].strip() for line in log.splitlines() if 'GB_SAMPLE: ' in line]
    if version == 6:
        require('consent permitted' in steps, 'missing consent')
        if arm == 'banner':
            require(steps.index('consent permitted') < steps.index('sdk start')
                    < steps.index('sdk ready') < steps.index('banner requested'), 'bad start order')
        require(steps.count('sdk start') == int(arm == 'banner'), 'unexpected SDK start')
    require(steps.count('sdk ready') == int(version == 5 or arm == 'banner'), 'unexpected SDK readiness')
    banner = [s for s in steps if s.startswith('banner ')]
    # A network refresh may load again within one requested view.
    loaded = requested = False
    releases = 0
    for event in banner:
        if event == 'banner requested' and not requested:
            requested = True
        elif event == 'banner loaded' and requested:
            loaded = True
        elif event == 'banner released' and loaded:
            releases += 1
            loaded = requested = False
        else:
            raise ValueError('unexpected callback ' + event)
    require(not requested and releases == (10 if arm == 'banner' else 0), 'unpaired banner lifecycle')


def review(folder, arm, version):
    validate_events((folder/'events.log').read_text(), arm, version)
    with (folder/'samples.csv').open() as stream:
        rows = list(csv.DictReader(stream))
    apps = [r for r in rows if r['role'] == 'app']
    require(len({r['pid'] for r in apps}) == 1, 'PID changed')
    def key(r):
        return r['phase'], int(r['cycle']), int(r['mark'])
    require([key(r) for r in apps] == list(timeline(arm, version)), 'incomplete timeline')
    groups = {}
    for r in rows:
        require(r['arm'] == arm and r['role'] in ('app','renderer'), 'mixed run')
        require(all(int(r[f]) >= 0 for f in FIELDS) and int(r['TOTAL PSS']) > 0, 'bad memory data')
        require(0 <= float(r['seconds']) - int(r['mark']) <= 5, 'sample out of window')
        group = groups.setdefault(key(r), {})
        require(r['pid'] not in group and (bool(group) == (r['role']=='renderer')), 'invalid PID group')
        group[r['pid']] = r
    print('v%d %s • MiB except counts, mark & elapsed seconds' % (version, arm))
    print('phase cycle mark elapsed | app PSS graphics java native code privateOther swapPss RSS WebViews | renderer PSS per PID')
    for r in apps:
        print(*key(r), r['seconds'], '|', *('%.2f' % (int(r[f])/1024) for f in FIELDS[:-1]), r['WebViews'], '|',
              *('%s=%.2f' % (pid,int(entry['TOTAL PSS'])/1024)
                for pid,entry in groups[key(r)].items() if entry['role']=='renderer'))
    return {key(r): int(r['TOTAL PSS']) / 1024 for r in apps}


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('control', type=Path)
    parser.add_argument('banner', type=Path)
    parser.add_argument('--candidate', type=Path)
    args = parser.parse_args()
    a = review(args.control, 'control', 5)
    b = review(args.banner, 'banner', 5)
    if args.candidate:
        review(args.candidate, 'banner', 6)
    for n in [1, 10]:
        for t in [0, 30, 60, 120]:
            def delta(run):
                return run['off',n,t] - run['initialized',0,120]
            print('v5 off', n, t, 'app Δ since SDK ready +120s (MiB) A %.2f B %.2f B-A %.2f' %
                  (delta(a),delta(b),delta(b)-delta(a)))

"""Compare equal-duration slices of a validated Android endurance run."""
from pathlib import Path
from statistics import median
from CompareAndroidRender import memory
from MeasureAndroidPlay import require
import sys


def review(folder):
    samples = sorted(folder.glob('pss-*.txt'))
    require([p.name for p in samples]==[f'pss-{t:04d}.txt' for t in range(15,1201,15)],'PSS cadence')
    rows=[memory(p) for p in samples]
    print('Five-minute medians (MiB), categories overlap. Swap is not an extra PSS cost.')
    for k in rows[0]:
        values=[row[k] for row in rows]
        print(k, ' '.join(f'{median(values[i:i+20]):.2f}' for i in range(0,80,20)))
    print('within 300 MiB',sum(row['TOTAL PSS']<=300 for row in rows),'/ 80')
    frames=list(map(int,(folder/'frames-ns.txt').read_text().splitlines()))
    for before,after in zip(frames,frames[1:]):
        if after-before>50_000_000:
            print(f'long frame at +{after/1e9:.3f}s duration={(after-before)/1e6:.2f} ms')


if __name__=='__main__':
    review(Path(sys.argv[1]))

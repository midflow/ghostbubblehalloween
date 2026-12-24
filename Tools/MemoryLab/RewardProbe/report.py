"""Report a single preview after checking callbacks, gaps and the recovery window."""
import csv
import json
from pathlib import Path
import sys


def summarize(rows, events):
    video = [(t, name) for t,name in events if name.startswith('video ')]
    if [name for t,name in video] != ['video '+s for s in ('requested','loaded','shown','earned','dismissed')]:
        raise ValueError('Expected one completed video')
    times = [t for t,_ in video]
    if times != sorted(times):
        raise ValueError('Unordered events')
    begin,_,shown,earned,end = times
    samples = [int(row['ms']) for row in rows]
    if (not samples or samples[0] >= begin or samples[-1] < end+30000 or
            any(not 0 < b-a <= 2200 for a,b in zip(samples,samples[1:]))):
        raise ValueError('Missing baseline, recovery or continuous coverage')
    if any(int(row['TOTAL PSS']) <= 0 for row in rows):
        raise ValueError('Bad PSS')
    def point(row):
        return dict(ms=int(row['ms']), **{key:round(int(row[key])/1024,2)
            for key in ('TOTAL PSS','Graphics','GL','EGL','Native Heap','Java Heap','Private Other','TOTAL RSS')})
    def peak(lo,hi):
        pool=[row for row in rows if lo <= int(row['ms']) < hi]
        if not pool:
            raise ValueError('Missing phase')
        return max(pool,key=lambda row:int(row['TOTAL PSS']))
    top=peak(begin,end)
    recovered=next(row for row in rows if int(row['ms'])>=end+30000)
    return dict(unit='MiB', count=len(rows), first=point(rows[0]), max_during=point(top),
                peak_minus_earned_ms=int(top['ms'])-earned,
                max_before_earned=point(peak(shown,earned)), max_after_earned=point(peak(earned,end)),
                recovery30=point(recovered),
                post30_minus_first_mib=round((int(recovered['TOTAL PSS'])-int(rows[0]['TOTAL PSS']))/1024,2))


if __name__ == '__main__':
    path=Path(sys.argv[1])
    with (path/'memory.csv').open() as source:
        data=list(csv.DictReader(source))
    events=[(int(t),name) for line in (path/'events.txt').read_text().splitlines()
            for t,name in [line.split(' ',1)]]
    print(json.dumps(summarize(data,events),indent=2))

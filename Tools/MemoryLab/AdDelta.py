"""Calculate changes inside each ad trace. Do not pool emulator and phone samples."""
import csv
from pathlib import Path
from statistics import median
import sys

FIELDS=('total_pss_kib','graphics_kib','java_heap_kib','native_heap_kib','code_kib','private_other_kib')

def summarize(paths):
    print('deltas in MiB', *FIELDS)
    for path in paths:
        with path.open() as f:
            rows=list(csv.DictReader(f))
        if len(rows)<7:
            raise ValueError('short trace')
        if 'device_ms' in rows[0]:
            events={}
            for line in path.with_name('events.txt').read_text().splitlines():
                stamp,name=line.split(' ',1)
                if name.startswith('video '):
                    if name in events:
                        raise ValueError('duplicate callback')
                    events[name]=int(stamp)
            start=events['video requested']
            end=events['video dismissed']
            base=[r for r in rows if int(r['device_ms'])<start][-3:]
            active=[r for r in rows if start<=int(r['device_ms'])<=end]
            recovered=next(r for r in rows if int(r['device_ms'])>=end+60000)
            if len(base)!=3 or int(recovered['device_ms'])>end+62200:
                raise ValueError('incomplete intervals')
            label='60s'
        else:
            base=rows[:3]
            active=rows[3:]
            recovered=rows[-1]
            label='last'
        peak=max(active,key=lambda r:int(r[FIELDS[0]]))
        for key,row in [('peak',peak),(label,recovered)]:
            print(path.parent.name,path.stem,key,*(round((int(row[k])-median(int(r[k]) for r in base))/1024,2) for k in FIELDS))

if __name__=='__main__':
    summarize(map(Path,sys.argv[1:]))

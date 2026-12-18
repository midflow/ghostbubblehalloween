"""Recheck one ordered series of ten raw AdRecovery folders from a single session."""
import csv
from pathlib import Path
import sys

from AdRecovery import FIELDS, require, review


def series(paths):
    require(len(paths)==10,'expected ten separate cycles')
    previous=-1
    for path in paths:
        with (path/'memory.csv').open(newline='') as handle:
            reader=csv.reader(handle)
            require(next(reader)==FIELDS,'unexpected schema')
            rows=[]
            for row in reader:
                require(len(row)==len(FIELDS),'incomplete sample')
                rows.append([int(v) for v in row[:3]])
        events=[]
        for line in (path/'events.txt').read_text().splitlines():
            stamp,name=line.split(' ',1)
            events.append((int(stamp),name))
        stats=review(rows,events,'video')
        require(rows[0][0]>previous,'duplicate or overlapping capture')
        previous=rows[-1][0]
        yield {'cycle':path.name,**{k:round(v,2) for k,v in stats.items()}}


if __name__=='__main__':
    results=list(series(list(map(Path,sys.argv[1:]))))
    writer=csv.DictWriter(sys.stdout,fieldnames=list(results[0]))
    writer.writeheader()
    writer.writerows(results)

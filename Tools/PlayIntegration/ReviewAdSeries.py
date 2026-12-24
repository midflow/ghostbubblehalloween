"""Recheck one ordered series of ten raw AdRecovery folders from a single session."""
import csv
import json
import statistics
import re
from pathlib import Path
import sys

from AdRecovery import FIELDS, GUEST, PACKAGE, require, review


def series(paths, *, historical=False):
    require(len(paths)==10,'expected ten separate cycles')
    previous=-1
    session=None
    environment=None
    for path in paths:
        marker=path/'session.txt'
        if historical:
            require(not marker.exists(), 'use normal review for new captures')
        else:
            require(marker.is_file(), 'missing single-session evidence, use AdRecovery.py --ten')
            token=marker.read_text().strip()
            require(re.fullmatch('[0-9a-f]{32}',token) and session in (None,token),
                    'invalid or mixed session evidence')
            session=token
            health=json.loads((path/'health.json').read_text())
            require(health['same_process'] is True and
                    health['events']==dict(am_crash=0,am_anr=0,am_kill=0,am_proc_died=0),
                    'process change or Android incident')
            key=(health['target'],health['package'])
            require(key[0] in ('usb','emulator') and key[1] in (GUEST,PACKAGE)
                    and environment in (None,key),'mixed or unknown target')
            environment=key
        with (path/'memory.csv').open(newline='') as handle:
            reader=csv.reader(handle)
            require(next(reader)==FIELDS,'unexpected schema')
            rows=[]
            for row in reader:
                require(len(row)==len(FIELDS),'incomplete sample')
                rows.append([int(v) for v in row[:3]])
                require(rows[-1][1]>0 and 0<=rows[-1][2]<=rows[-1][1], 'invalid PSS counters')
            require(rows and row[FIELDS.index('activity')]=='game', 'no return to game at recovery')
        events=[]
        for line in (path/'events.txt').read_text().splitlines():
            stamp,name=line.split(' ',1)
            events.append((int(stamp),name))
        stats=review(rows,events,'video')
        require(rows[0][0]>previous,'duplicate or overlapping capture')
        previous=rows[-1][0]
        yield {'cycle':path.name,'session':'historical_unverified' if historical else 'matched',
               'target':environment[0] if environment else 'unknown', **stats}


def trend(results):
    require(len(results)==10,'expected ten cycles')
    # Keep cold-start cost visible but compare warmed-up sessions separately.
    data={'target':results[0]['target'],'first_tail':results[0]['tail_median']}
    for name in ('base','tail_median','graphics_tail_median'):
        values=[r[name] for r in results]
        early=statistics.median(values[1:4])
        late=statistics.median(values[7:10])
        data[name]=dict(cycles_2_4=early,cycles_8_10=late,change=late-early)
    return data


if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('paths',type=Path,nargs='+')
    parser.add_argument('--summary',type=Path,help='write warm-session comparisons in MiB as JSON')
    parser.add_argument('--historical',action='store_true',help='unmarked pre-closure evidence only, never candidate proof')
    args=parser.parse_args()
    results=list(series(args.paths,historical=args.historical))
    if args.summary:
        with args.summary.open('x') as out:
            json.dump(trend(results),out,indent=2)
    writer=csv.DictWriter(sys.stdout,fieldnames=list(results[0]))
    writer.writeheader()
    writer.writerows(results)

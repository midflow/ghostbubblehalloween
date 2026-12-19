"""Compare only fully observed menu, board, three shots and six settled samples."""
from pathlib import Path
import re
import statistics
import sys

def extract(path):
    rows=(path/'events.txt').read_text().splitlines()
    logs=[dict(re.findall(r'(\w+)=(\S+)',line)) for line in rows]
    if [s['stage'] for s in logs]!=['menu','board']+['shot']*3+['settled']*6:
        raise ValueError('incomplete trace')
    for field in ('render','api','dev'):
        if len({s[field] for s in logs})!=1:
            raise ValueError('inconsistent '+field)
    for i,s in enumerate(logs[1:]):
        if s['phase']!='Ready' or int(s['seq'])!=min(i,3) or s['level']!='1':
            raise ValueError('unexpected shot sequence')
    states=[s['hash'] for s in logs[1:]]
    if len(set(states[3:]))!=1:
        raise ValueError('board changed after shots')
    return logs[0],tuple(states)

def memory(path):
    raw=path.read_text()
    def read(label):
        matches=re.findall(r'\b'+re.escape(label)+r':\s*(\d+)',raw)
        if len(matches)!=1:
            raise ValueError('missing or ambiguous '+label)
        return int(matches[0])/1024
    data={k:read(k) for k in ('TOTAL PSS','TOTAL RSS','Graphics','Code','Native Heap','Private Other','Java Heap')}
    swap='TOTAL SWAP PSS' if 'TOTAL SWAP PSS:' in raw else 'TOTAL SWAP (KB)'
    data[swap]=read(swap)
    return data

def compare(paths):
    control=None
    for path in paths:
        info,states=extract(path)
        key=(info['render'],states)
        if control is not None and control!=key:
            raise ValueError('changed board or resolution')
        control=key
        print(path.name,info['dev'],info['render'],info['api'],*states[:4])
        samples=[memory(path/f'{i:02}.txt') for i in range(1,12)]
        for stage,group in [('menu',samples[:1]),('board',samples[1:2]),('shots',samples[2:5]),('settled',samples[5:])]:
            print(stage,*(f'{k}={statistics.median(r[k] for r in group):.2f}' for k in group[0] if all(k in r for r in group)))

if __name__=='__main__':
    compare(list(map(Path,sys.argv[1:])))

"""Compare QA render probes. Check actual game dimensions and replay state before reporting PSS."""
from pathlib import Path
import argparse
import re
import statistics
from MeasureAndroidPlay import require,summarize
from ReviewRescueSoak import check_turns

FIELDS=('TOTAL PSS','Graphics','Private Other','Native Heap','Code','TOTAL SWAP PSS')


def memory(path):
    text=path.read_text()
    result={}
    for field in FIELDS:
        m=re.search(r'\b'+re.escape(field)+r':\s+(\d+)',text)
        require(m,'missing '+field+' in '+path.name)
        result[field]=int(m[1])/1024
    return result


def read(path,width):
    lines=(path/'events.txt').read_text().splitlines()
    sizes={tuple(map(int,m.groups())) for line in lines
           if (m:=re.match(r'GB_PERF scene=game render=(\d+)x(\d+) ',line))}
    require(len(sizes)==1,'missing or unstable game resolution')
    w,h=sizes.pop()
    require(w==width and abs(h-width*2712/1220)<=1,'unapplied cap or aspect mismatch')
    require(check_turns(lines)==3,'expected three matched shots')
    times=list(map(int,(path/'frames-ns.txt').read_text().splitlines()))
    require(times[-1]-times[0]>=14_000_000_000,'short timing sample')
    # Projection can change the last digits of the angle. Compare every other
    # shot field verbatim and report the maximum raw aim delta independently.
    shots=[dict(s.split('=',1) for s in line.split()[1:]) for line in lines if line.startswith('SHOT ')]
    aim=[tuple(map(float,s.pop('aim').split(','))) for s in shots]
    samples=[memory(f) for f in sorted(path.glob('settled-*.txt'))]
    return dict(size=f'{w}x{h}',shots=shots,aim=aim,timing=summarize(times),
                loaded=memory(path/'loaded.txt'),played=memory(path/'played.txt'),samples=samples)


def compare(root):
    records=[read(root/name,width) for name,width in [('native',1220),('900',900),('720',720)]]
    if (root/'control').is_dir():
        records.append(read(root/'control',1220))
    base=records[0]
    for row in records:
        require(base['shots']==row['shots'],'shot records differ')
        delta=max(abs(x-y) for a,b in zip(row['aim'],base['aim']) for x,y in zip(a,b))
        print(row['size'],row['timing'],f'max_abs_aim_delta={delta:.7f}')
        for key in ['loaded','played']:
            print(key,'MiB',', '.join(f'{k}={v:.2f}' for k,v in row[key].items()))
        if row['samples']:
            values=[m['TOTAL PSS'] for m in row['samples']]
            print(f'settled n={len(values)} median={statistics.median(values):.2f} MiB peak={max(values):.2f} MiB')


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('root',type=Path)
    compare(parser.parse_args().root)

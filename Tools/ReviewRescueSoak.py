"""Check a continuous Rescue 17 capture independently from the driver."""
import argparse
from pathlib import Path
import re
import statistics

from PlayIntegration.PssPolicy import GAMEPLAY_MIB, within_budget
from MeasureAndroidPlay import require,window,summarize
from RescueSoak import CELLS,HASHES


def check_turns(lines):
    shots=[]
    boards=0
    seq=0
    for line in lines:
        if line.startswith('GB_BRIEF '):
            require((not boards or seq==3) and line.startswith('GB_BRIEF mode=Rescue level=62 '),'partial board or unexpected stage')
            seq=0
            boards+=1
        elif line.startswith('SHOT '):
            require(boards>0 and seq<3,'unexpected shot')
            require(line.startswith(f'SHOT level=62 seed=1729 seq={seq+1} ') and
                    f' cell={CELLS[seq]} ' in line and f' after={HASHES[seq]} ' in line and
                    ' result=Ready ' in line,'board divergence')
            shots.append(line)
            seq+=1
        elif line.startswith('GB_END '):
            raise ValueError('unexpected terminal state')
    require(shots,'no gameplay')
    return len(shots)


def unity_memory(lines):
    """Unity counters are bytes, independent of Android PSS and swap."""
    samples = []
    for line in lines:
        if not line.startswith('GB_PERF scene=game '):
            continue
        match = re.fullmatch(r'GB_PERF scene=game render=\d+x\d+ allocated=(\d+) '
                             r'reserved=(\d+) managed=(\d+) texture=(\d+)', line)
        require(match, 'malformed Unity memory sample')
        samples.append(tuple(map(int, match.groups())))
    if len(samples) < 2:
        print('Unity memory trend unavailable')
        return
    for key, values in zip(('allocated', 'reserved', 'managed', 'texture'), zip(*samples)):
        mib = [value / 1048576 for value in values]
        rises = sum(a < b for a, b in zip(values, values[1:]))
        print(f'Unity {key} MiB samples={len(values)} first={mib[0]:.2f} last={mib[-1]:.2f} '
              f'delta={mib[-1]-mib[0]:+.2f} increases={rises}/{len(values)-1}')


def memory(folder):
    samples=sorted(folder.glob('pss-*.txt'))
    labels=[int(p.stem[4:]) for p in samples]
    require(labels and labels==list(range(15,labels[-1]+1,15)) and labels[-1]>=1200,'incomplete PSS cadence')
    medians={}
    for field in ('TOTAL PSS','TOTAL RSS','Java Heap','Graphics','Private Other','Code','Native Heap','TOTAL SWAP PSS'):
        values=[]
        for p in samples:
            match=re.search(re.escape(field)+r':\s+(\d+)',p.read_text())
            require(match,'missing '+field)
            values.append(int(match[1])/1024)
        medians[field]=statistics.median(values)
        print(f'{field} MiB samples={len(values)} min={min(values):.2f} median={statistics.median(values):.2f} '
              f'max={max(values):.2f} first5min={statistics.median(values[:20]):.2f} last5min={statistics.median(values[-20:]):.2f}')
        if field=='TOTAL PSS':
            print(f'PSS samples >{GAMEPLAY_MIB} MiB: {sum(not within_budget(v*1024) for v in values)}')
            # Keep historical output for comparing old captures.
            print(f'PSS samples >=250 MiB: {sum(v>=250 for v in values)}')
    return medians


def check_surface(lines, width):
    sizes={tuple(map(int, match.groups())) for line in lines
           if (match:=re.match(r'GB_PERF scene=game render=(\d+)x(\d+) ',line))}
    require(len(sizes)==1,'missing or unstable gameplay surface')
    w,h=sizes.pop()
    require(w==width and abs(h-width*2712/1220)<=1, 'unexpected game render dimensions')
    return f'{w}x{h}'


def check_census(lines):
    particles = []
    # Census can fire on the initial board after capture starts. Validate
    # its walls and particles too, but count only completed restarts.
    last = None
    for line in lines:
        if not line.startswith('GB_CENSUS '):
            continue
        match = re.match(r'GB_CENSUS restart=(\d+) edges=2 walls=2(?: |$)', line)
        require(match, 'unexpected wall or guide count')
        restart = int(match[1])
        require(restart in (0, 1) if last is None else restart == last + 1,
                'expected consecutive restart samples')
        last = restart
        if restart % 10 == 0:
            sample = re.search(r' particles=(\d+)\b', line)
            require(sample, 'missing particle census')
            particles.append(int(sample[1]))
    require(last is not None and last >= 50,
            'need at least 50 consecutive restart samples')
    require(max(particles)-min(particles) <= 3, 'particle systems growing across restarts')
    print('particle samples', particles)
    print(f'confirmed restarts={last} guides=2 walls=2')


def review(folder,width=None,check_restarts=False):
    windows=(folder/'windows.txt').read_text().splitlines()
    require(len(windows)==20,'need twenty complete minutes')
    stamps=list(map(int,(folder/'frames-ns.txt').read_text().splitlines()))
    require(stamps[0]==0,'missing start')
    timeline=[line.split(' ',1) for line in (folder/'timeline.txt').read_text().splitlines()]
    require(all(1<=int(n)<=20 for n,_ in timeline),'outside capture')
    if width:
        size=check_surface([s for _,s in timeline],width)
        print('verified gameplay surface',size)
    count=check_turns([s for _,s in timeline])
    if check_restarts:
        check_census(s for _,s in timeline)
        require(count >= 150, 'need fifty verified triplets')
    start=0
    fps=[]
    for i,line in enumerate(windows,1):
        shots=sum(s.startswith('SHOT ') for n,s in timeline if int(n)==i)
        prefix=f'minute={i} shots={shots} '
        require(shots>0 and line.startswith(prefix),'inactive or inconsistent minute')
        end=start+int(re.search(r'frames=(\d+)',line)[1])-1
        require(end<len(stamps) and line==prefix+window(stamps[start:end+1]),'frame trace mismatch')
        fps.append(float(re.search(r'fps=([\d.]+)',line)[1]))
        start=end
    require(start==len(stamps)-1,'unexpected extra frames')
    print(f'active=20/20 shots={count} triplets={count//3} trailing_shots={count%3}')
    print(summarize(stamps))
    print(f'minute FPS range {min(fps):.2f} to {max(fps):.2f}')
    medians=memory(folder)
    unity_memory(s for _,s in timeline)
    return medians['TOTAL PSS'], (len(stamps)-1)*1e9/stamps[-1]


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('folder',type=Path)
    parser.add_argument('--width',type=int,choices=(720,900,1220))
    parser.add_argument('--check-restarts',action='store_true')
    args=parser.parse_args()
    review(args.folder,args.width,args.check_restarts)

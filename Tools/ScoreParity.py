"""Audit cumulative score at every step, including the transition to Win."""
from pathlib import Path
import re,sys
from CheckPhysicsReplay import require

def trace(lines):
    events=[line for line in lines if line.startswith(('SCORE_STEP ','SHOT level='))]
    require(events and len(events)%2==0,'incomplete score/shot pairs')
    result=[]
    last=0
    for index in range(0,len(events),2):
        header,shot=events[index:index+2]
        score=re.fullmatch(r'SCORE_STEP level=(\d+) turn=(\d+) total=(\d+)',header)
        require(score and re.match(rf'SHOT level={score[1]} seed=-?\d+ seq={score[2]} ',shot),'score identity')
        if score[2]=='1': last=0
        require(int(score[3])>=last,'score decreased')
        last=int(score[3])
        result.append(header)
    return result

def mode_scores(root):
    folder=root/'practice-probe'
    count=shots=0
    output=[]
    for mode in ('Rescue','Boss','Precision'):
        for seed in ((1729,) if mode=='Precision' else (1729,42,2026)):
            if seed==1729:
                paths=[folder/(mode+'.log'),*sorted((folder/'verification').glob(mode+'-search*.log'))]
                replay=folder/'verification'/(mode+'-replay.log')
            else:
                paths=sorted((folder/'extra-seeds').glob(f'{mode}-{seed}-search*.log'))
                replay=folder/'extra-seeds'/f'{mode}-{seed}-replay.log'
            def collect(files):
                wins={}
                for file in files:
                    lines=file.read_text(errors='replace').splitlines()
                    series=iter(trace(lines))
                    route=[]
                    for line in lines:
                        if line.startswith('WIN_STEP '):
                            route.append((line,next(series)))
                        elif line.startswith('PRACTICE '):
                            fields=dict(x.split('=') for x in line.split()[1:])
                            require(len(route)==int(fields['sequence']),'mode sequence')
                            if fields['result']=='Win':
                                wins[int(fields['stage'])]=route
                            route=[]
                    require(not route and not list(series),'unaccounted score')
                return wins
            wins=collect(paths)
            require(wins==collect([replay]) and len(wins)==(15 if mode=='Boss' else 30),'mode score drift')
            turns=sum(map(len,wins.values()))
            output.append(f'{mode} {seed}: {len(wins)} routes, {turns} matching scores')
            count+=len(wins)
            shots+=turns
    return '\n'.join(output+[f'{count} mode routes, {shots} matching scores'])

def compare(root):
    total=0
    for seed in (1729,42,2026):
        reference=None
        for path in [*(root/'cadence'/f's{seed}f{fps}.log' for fps in (30,60,120)),
                     root/'variable'/f'jitter-{seed}.log']:
            lines=path.read_text(errors='replace').splitlines()
            require(path.with_suffix('.exit').read_text().strip()=='0' and 'CAMPAIGN_SMOKE result=0' in lines,'Unity exit')
            rows=trace(lines)
            if reference is None: reference=rows
            require(reference==rows,'changed score '+path.name)
            total+=len(rows)
    require(total==344,'cadence coverage')
    return f'{total} matching score observations across 30/60/120 Hz and variable pacing\n'+mode_scores(root)

if __name__=='__main__':
    print(compare(Path(sys.argv[1])))

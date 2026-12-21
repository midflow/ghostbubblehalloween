"""Calibrate draft medal bands from paired score samples. Human review stays separate."""
import csv,re,sys
from collections import Counter
from pathlib import Path
from CheckPhysicsReplay import require

def rate(full,limited,apply=False):
    path=Path('Tools/Campaign/Candidates.tsv')
    with path.open() as f:
        stages=list(csv.DictReader(f,delimiter='\t'))
    data={}
    for root in (full,limited):
        with (root/'balance.csv').open() as stream:
            for row in csv.DictReader(stream):
                key=tuple(int(row[k]) for k in ('id','seed','policy'))
                require(key not in data,'duplicate case')
                data[key]=row
    require(len(data)==459,'expected 51 x 3 x 3')
    report=[]
    for stage in stages:
        level=int(stage['id'])
        paired=[]
        constrained=[]
        costs=[]
        for seed in (1729,42,2026):
            for policy in (0,4,8):
                row=data[level,seed,policy]
                require(row['budget']==stage['budget'],'shot budget changed')
                won=row['result']=='Win'
                moves=int(row['shots'])
                if policy==8:
                    constrained.append(str(moves) if won else 'Loss')
                    continue
                require(won,'full solver failure')
                costs.append(moves)
                log=full/f'{seed}-{policy}-1.txt'
                require(log.with_suffix('.exit').read_text().strip()=='0','replay failure')
                replay=int(re.search(rf'^DRAFT_SCORE level={level} score=(\d+)$',log.read_text(),re.M)[1])
                require(int(row['score'])==replay,'score drift')
                paired.append(replay)
        # Require identical scores in each pair. Aim for a reachable first medal
        # and two out of six full-policy runs reaching the top band.
        scores=sorted(paired)
        one=min(int(stage['star1']),scores[0])
        three=max(one+20,scores[4]//10*10)
        # Preserve a visible gap even when all six runs score equally.
        two=max(one+10,min((one+three)//20*10,scores[1]//10*10))
        losses=constrained.count('Loss')
        near=sum(x!='Loss' and int(stage['budget'])-int(x)<=1 for x in constrained)
        difficulty='Hard' if losses>=2 or (losses==1 and near==2) else 'Standard'
        if apply:
            stage.update(star1=str(one),star2=str(two),star3=str(three),difficulty=difficulty)
        require(0<int(stage['star1'])<int(stage['star2'])<int(stage['star3'])<=scores[-1],'medal range')
        report.append([level,stage['difficulty'],stage['budget'],min(costs),max(costs),*constrained,
                       scores[0],scores[-1],sum(x>=int(stage['star3']) for x in scores)])
    if apply:
        with path.open('w') as stream:
            writer=csv.DictWriter(stream,fieldnames=list(stages[0]),delimiter='\t',lineterminator='\n')
            writer.writeheader()
            writer.writerows(stages)
    with open('docs/DRAFT_BALANCE.csv','w') as f:
        writer=csv.writer(f,lineterminator='\n')
        writer.writerow('id difficulty budget minShots maxShots limited1729 limited42 limited2026 pairedLow pairedHigh topBandOf6'.split())
        writer.writerows(report)
    print(Counter(x[1] for x in report),Counter(x[5:8].count('Loss') for x in report))

if __name__=='__main__':
    rate(Path(sys.argv[1]),Path(sys.argv[2]),'--apply' in sys.argv)

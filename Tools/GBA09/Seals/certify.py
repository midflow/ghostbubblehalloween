"""Join the complete discrete upper bound with constructive Physics2D witnesses.
No angle sampling is used to *exclude* possible hits.
"""
import csv, math, re, subprocess, sys, tempfile
from pathlib import Path

def need(condition,detail):
    if not condition:
        raise ValueError(detail)

def rows(file):
    with file.open() as f:
        return list(csv.DictReader(f))

def mandatory_bank(move):
    # Expand both discs by projectile radius. A post occludes the entire
    # direct cone and ends before the target begins. Leave > 1 degree slack.
    tower=int(move['move'][0])-1
    depth=(int(move['before'].split('.')[0])>>(4*tower))&15
    def interval(x,y,r):
        a=math.atan2(x,y)
        size=math.asin(r/math.hypot(x,y))
        return a-size,a+size
    x,y=abs(168*tower-252),680-(depth-1)*76
    lo,hi=interval(x,y,54)
    a,b=interval(132,292,56)
    pad=math.radians(1)
    return a+pad<lo and hi<b-pad and math.hypot(132,292)+56<math.hypot(x,y)-54

def certify(d,exe,mono):
    need((d/'unity.exit').read_text().strip()=='0','Unity failed or incomplete')
    source=Path('Assets/SweetHalloween')
    boards=source/'Resources/TetSeals.txt'
    # Reproduce the same relaxation, including all cuts and mutations.
    with tempfile.TemporaryDirectory(dir=d) as scratch:
        run=subprocess.check_output([mono,exe,boards,scratch])
        need(run==(d/'search.log').read_bytes(),'search drift')
        for record in Path(scratch).iterdir():
            need(record.read_bytes()==(d/record.name).read_bytes(),record.name)
    mechanics=(source/'Scripts/Specials/SealPuzzle.cs').read_text()
    for expr in ['Wall=354, Top=680, Pitch=76, Ball=22, Target=32, Stone=34',
                 '(i-2)*168+84','Top-(depth-1)*Pitch','side*132','PostY=292']:
        need(expr in mechanics,'geometry changed, recompute occlusion')
    log=(d/'unity.log').read_text()
    solution=rows(d/'contacts.csv')
    frames=rows(d/'frames.csv')
    need('SEAL_FRAME_REPLAY passed' in log and len(frames)==len(solution)*24,'missing frame gates')
    for key in ('30','60','120','0'):
        for seed in (1729,17,97,509,2027,7919):
            seq=[f for f in frames if f['cadence']==key and int(f['seed'])==seed]
            need([(f['stage'],f['turn'],f['state'],f['route']) for f in seq]==
                 [(r['stage'],r['turn'],r['after'],r['route']) for r in solution], 'frame drift')
            need(all(abs(float(f['actual'])-1/int(f['requested']))<.0001 for f in seq),'clock')
    with (d/'proof.csv').open('w') as stream:
        out=csv.writer(stream,lineterminator='\n')
        out.writerow('stage route status paths minimum nodes edges cuts variants required_banks swaps spells width_min'.split())
        for line in boards.read_text().splitlines():
            _,stage,_,kind,ammo,budget,swaps,_,layout=line.split()
            total=sum(len(c)//3 for c in layout.split('/'))
            need(total==int(budget),'one-link lower bound')
            path=(d/(stage+'.paths')).read_text().splitlines()
            count=2 if stage in ('5','6','12','17') else 1
            status='DUAL_PROVEN' if count==2 else 'UNIQUE_PROVEN'
            need(len(path)==count and f'SEAL stage={stage} verified={count} candidateStatus={status}' in log,stage)
            if count==2:
                a,b=map(str.split,path)
                fork=next(i for i in range(total) if a[i]!=b[i])
                need(0<fork<=total-3 and a[fork][0]!=b[fork][0] and a[fork+1]!=b[fork+1],stage)
                loss=rows(d/(stage+'-loss.csv'))
                need(len(loss)==total and int(loss[-1]['remaining'])>0 and
                     [i for i,r in enumerate(loss) if r['route']=='B']==[fork],stage)
            for index,words in enumerate(path):
                route="AB"[index]
                moves=[r for r in solution if r['stage']==stage and r['route']==route]
                need(' '.join(r['move'] for r in moves)==words and len(moves)==total,'witness')
                need(moves[-1]['after'].startswith('0.') and all(x['after']==y['before'] for x,y in zip(moves,moves[1:])),'continuity')
                forced=[r for r in moves if mandatory_bank(r)]
                need(all(r['bank']=='True' for r in forced),'direct bypass')
                if kind.endswith('Boss'):
                    need(len(forced)>=(1 if stage=='6' else 2),stage)
                if stage=='18':
                    need(any(r['move'][2]=='3' for r in moves) and {r['phase'] for r in moves}=={'1','2','3'},'core')
                alternatives=[r for r in rows(d/(stage+'.csv')) if r['route']==route]
                recover=[(int(x['turn']),x['alternative']) for x in alternatives if x['recoverable_upper_bound']=='True']
                expected=[(fork+1,path[1-index].split()[fork])] if count==2 else []
                need(recover==expected,'recoverable mutation')
                need({int(x['turn']) for x in alternatives}==set(range(1,total+1)),'missing mutation')
                data=rows(d/(stage+route+'-pacing.csv'))
                need({(int(r['seed']),int(r['hz'])) for r in data}==
                     {(k,h) for k in (1729,17,97,509,2027,7919) for h in (0,30,60,120)} and
                     all(r['end']==moves[-1]['after'] and int(r['restoreChecks'])==total for r in data),'cadence')
                summary=next(l for l in run.decode().splitlines() if l.startswith(stage+' '))
                out.writerow([stage,route,status,count,total,*re.findall(r'(?:nodes|edges|cut)=(\d+)',summary),
                              len(alternatives),len(forced),sum(x['move'][1]=='S' for x in moves),
                              sum(x['move'][2]!='0' for x in moves),min(float(x['width']) for x in moves)])
    print((d/'proof.csv').read_text())

if __name__=='__main__':
    certify(Path(sys.argv[1]),Path(sys.argv[2]),Path(sys.argv[3]))

"""Verify independent Unity replays and generate a comparable table for each strategy."""
from Seals.catalog import regular
import csv,sys,statistics
from pathlib import Path

def require(value,detail):
    if not value:raise ValueError(detail)

def load(root,policy,seed,kind):
    base=root/policy/f'{seed}-{kind}'
    text=base.with_suffix('.txt').read_text().splitlines()
    data={}
    seq=[]
    for row in text:
        if row.startswith('CONTACT_DRIFT'):raise ValueError(row)
        if row.startswith('CONTACT_CASE '):
            require('seed='+str(seed)+' ' in row and not seq,row)
        if row.startswith('WIN_STEP '):
            _,level,turn,move=row.split()
            fields=move.split(',')
            require(int(turn[5:])==len(seq)+1 and len(fields)==12,row)
            if policy!='full':require(fields[2]=='0',row)
            if policy=='restricted':require(fields[1]=='0',row)
            seq.append((int(level[6:]),move))
        if row.startswith('PRACTICE '):
            values=dict(word.split('=') for word in row.split()[1:])
            stage=int(values['stage'])
            require(stage not in data and len(seq)==int(values['sequence']) and
                    all(n==stage for n,_ in seq) and seq[-1][1].endswith(','+values['result']),row)
            data[stage]=(values['mode'],values['result'],[m for _,m in seq])
            seq=[]
    require(len(data)==len(regular) and not seq and set(data)==set(regular),base)
    status=int(any(result!='Win' for mode,result,moves in data.values()))
    require(f'CAMPAIGN_SMOKE result={status}' in text and int(base.with_suffix('.exit').read_text())==status,base)
    return data

def main(root):
    output=[]
    for seed in (17,97,509,2027,7919):
        full=load(root,'full',seed,'primary')
        require(full==load(root,'full',seed,'verify'),f'replay {seed}')
        swap=load(root,'swap',seed,'primary')
        plain=load(root,'restricted',seed,'primary')
        for n,(mode,result,moves) in full.items():
            path=root/f'full/host/Builds/WinSearch/60x2/{n:03}-{seed}.csv'
            require(path.read_text().splitlines()==moves and result=='Win',path)
            require(plain[n][0]==swap[n][0]==mode,n)
            output.append(dict(stage=n,mode=mode,seed=seed,shots=len(moves),left=int(moves[-1].split(',')[-2]),
              swaps=sum(m.split(',')[1]=='1' for m in moves),casts=sum(m.split(',')[2]!='0' for m in moves),
              combo=sum(m.split(',')[2]=='3' for m in moves),swap_only=swap[n][1],swap_shots=len(swap[n][2]),
              plain=plain[n][1],plain_shots=len(plain[n][2])))
    with (root/'balance.csv').open('w',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(output[0]),lineterminator='\n')
        w.writeheader()
        w.writerows(output)
    print('stage mode shots_min/median/max full swap plain')
    for n in regular:
        rows=[x for x in output if x['stage']==n]
        shots=[x['shots'] for x in rows]
        print(n,rows[0]['mode'],min(shots),statistics.median(shots),max(shots),len(rows),
              sum(x['swap_only']=='Win' for x in rows),sum(x['plain']=='Win' for x in rows))
    for key in ('shots','casts','swaps','combo'):print(key,sum(x[key] for x in output))
    print('short wins',[(x['seed'],x['stage']) for x in output if x['shots']<3])
    print('last shot',[(x['seed'],x['stage']) for x in output if x['left']==0])
    print('control wins',sum(x['swap_only']=='Win' for x in output),sum(x['plain']=='Win' for x in output))

if __name__=='__main__':main(Path(sys.argv[1]))

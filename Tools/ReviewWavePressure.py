"""Summarize actual Unity transitions, not a theoretical success probability."""
import csv,statistics,sys
from pathlib import Path

def parse(path,seed,fps):
    turns=rows=0
    wave=1
    left=ticks=None
    for line in path.read_text().splitlines():
        kind,*pairs=line.split()
        fields=dict(p.split('=',1) for p in pairs if '=' in p)
        if kind=='CONTACT_CASE':
            if (int(fields['seed']),int(fields['fps']))!=(seed,fps): raise ValueError('cadence')
        if kind=='GB_DROP': rows+=1
        if kind=='WAVE_TIMING':
            if int(fields['wave'])!=wave: raise ValueError('timing order')
            if left is None: raise ValueError('missing win')
            ticks=int(fields['tick'])
        if kind=='SHOT':
            turns+=1
            if turns!=int(fields['seq']): raise ValueError('shot order')
            if fields['result']=='Ready': continue
            if fields['result']!='Win': raise ValueError('incomplete run')
            left=int(fields['left'])
        if kind=='WAVE_ADVANCE':
            if int(fields['stage'])!=wave or ticks is None: raise ValueError('transition')
            group='intro' if wave<=2 else 'peak' if wave%5==0 else 'recovery' if wave%5==1 else 'ramp' if wave<8 else 'regular'
            yield (seed,fps,wave,group,turns,ticks/20,rows,left)
            wave+=1
            turns=rows=0
            left=ticks=None
    if wave!=61 or turns: raise ValueError('missing terminal')

def main(root):
    data=[row for seed,fps in [(1729,30),(42,60),(2026,120)]
          for row in parse(root/f'w{seed}/Endless.txt',seed,fps)]
    with (root/'waves.csv').open('w') as out:
        w=csv.writer(out)
        w.writerow(('seed','fps','wave','group','shots','active_seconds','drops','left'))
        w.writerows(data)
    for group in ('intro','ramp','peak','recovery','regular'):
        runs=[r for r in data if r[3]==group]
        print(group,'cleared',len(runs),'of',len(runs),'mean shots %.2f active sec %.2f drops %d min remaining %d'%(
            statistics.mean(r[4] for r in runs),statistics.mean(r[5] for r in runs),
            sum(r[6] for r in runs),min(r[7] for r in runs)))

if __name__=='__main__': main(Path(sys.argv[1]))

"""Compare the two GBQA routes differing only at the final shot."""
import re
import sys
from pathlib import Path
from CheckPhysicsReplay import require


def shots(text):
    return [dict(token.split('=',1) for token in row.split()[1:])
            for row in text.splitlines() if row.startswith('SHOT level=')]


def verify(win, loss, cold):
    good, bad, resumed = map(shots, (win,loss,cold))
    require(len(good)==len(bad)==15 and len(resumed)==1, 'unexpected shot count')
    require(good[:-1]==bad[:-1], 'opening inputs differ')
    for run in (good,bad):
        for index, row in enumerate(run,1):
            require(row['level']=='1' and row['seed']=='1729' and
                    int(row['seq'])==index and int(row['left'])==15-index,'shot budget')
            if index>1:
                require(row['before']==run[index-2]['after'] and run[index-2]['result']=='Ready','broken replay')
    a,b=good[-1],bad[-1]
    require(a['before']==b['before'] and a['color']==b['color'] and a['aim']!=b['aim'] and
            a['cell']=='68' and b['cell']=='64','missing decision point')
    require(a['result']=='Win' and 'GB_WAVE_CLEAR wave=1 ' in win and
            b['result']=='Lose' and 'reason=shots' in loss,'terminal outcomes')
    journal=re.findall(r'coins=(\d+) tickets=(\d+) assisted=(\d+) pending=(-?\d+)',loss+'\n'+cold)
    changes=[row for i,row in enumerate(journal) if not i or row!=journal[i-1]]
    require(changes==[('30','0','0','0'),('0','0','1','30'),('0','0','1','0')] and
            'coins=0 tickets=0 assisted=1 pending=0' in cold,'unexpected wallet change')
    step=resumed[0]
    require('GB_BRIEF mode=Endless level=1 opening=True shots=3' in cold and
            step['before']==b['after'] and step['seq']=='16' and step['left']=='2' and
            step['result']=='Win' and 'GB_WAVE_CLEAR wave=1 ' in cold,'continued board mismatch')
    print('14 identical shots, final board',a['before'],'cell 68 win / 64 loss')
    print('One 30-coin debit, restored',step['before'],'with 3 shots, win on turn 16')


if __name__=='__main__':
    verify(*(Path(p).read_text() for p in sys.argv[1:]))

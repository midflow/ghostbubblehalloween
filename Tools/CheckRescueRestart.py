"""Validate persisted economy across process boundaries from filtered GBQA logs."""
import sys
from pathlib import Path
from RescueRestart import wallet, require

def verify(root):
    previous=None
    for name,stage,coins,tickets,assists in [
        ('first',2,15,0,0),('repeat',2,15,0,0),('coins',4,15,0,1),
        ('buy',4,30,0,1),('ticket',4,0,1,1),('spent',4,0,0,2)]:
        rows=wallet((root/'restart'/f'{name}.txt').read_text())
        first=rows[0]
        require(first[0]=='load' and first[2:]==(stage,3,coins,tickets,assists,0),(name,first))
        if previous is not None:
            require(first[1]>=previous,'revision rollback at '+name)
        previous=rows[-1][1]
        if name=='buy':
            require(rows[-1][2:]==(4,3,0,1,1,0),'ticket grant')
        print(name,'revision',first[1],'unlocked',stage,'coins',coins,'tickets',tickets,'assists',assists)
    for folder,cost,balance,count in [('coin-flame',30,15,1),('flame',-1,0,2)]:
        text=(root/folder/'device.txt').read_text()
        rows=wallet(text)
        reserve=[r for r in rows if r[-1]!=0]
        require(len(reserve)==1 and reserve[0][2:]==(4,3,balance,0,count,cost),'reservation mismatch')
        require(rows[-1][1]>reserve[0][1] and rows[-1][2:]==(4,3,balance,0,count,0),'confirmation mismatch')
        require('reason=fuse ' in text and 'GB_FLAME stage=4 left=6' in
                text.split('reason=fuse ',1)[1].split('GB_FLAME stage=4 left=7')[-1]
                and text.split('reason=fuse ',1)[1].count('GB_FLAME stage=4 left=7')==1,'delivery missing')
        print(folder,'one reserve, confirmed, delivered and used')

if __name__=='__main__':
    verify(Path(sys.argv[1]))

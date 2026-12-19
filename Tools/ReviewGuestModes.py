"""Compare paired GBQA runs, leaving free-running timer differences visible."""
from pathlib import Path
import sys,re
from CheckSurvivalFlood import verify
from CheckPhysicsReplay import require

def review(root):
    for mode,path in [('Survival-flood','pressure-device/Survival-flood'),('Wave','pressure-device/Wave'),('Boss','mode-wins/Boss')]:
        runs=[]
        memory=[]
        for flavor in ('offline','guest'):
            d=root/flavor
            data=(d/(path+'.txt')).read_text()
            if mode=='Survival-flood': print(flavor,verify(data))
            if mode=='Wave':
                require('GB_WAVE_CLEAR wave=1 ' in data,'wave transition')
                data=(d/'pressure-device/Wave-before.txt').read_text()+data
            shots=[x for x in data.splitlines() if x.startswith(('SHOT level=', 'SCORE_STEP '))]
            require(any(x.startswith('SHOT ') for x in shots),'empty trace')
            runs.append(shots)
            memory.append(int(re.search(r'TOTAL PSS: (\d+)',(d/(mode+'-pss.txt')).read_text())[1])/1024)
        print(mode,'PSS at entry MiB offline %.2f guest %.2f delta %+.2f'%(memory[0],memory[1],memory[1]-memory[0]))
        require(runs[0]==runs[1],mode+' shot or score divergence')
        print(mode,'matched shot events and scores',sum(x.startswith('SHOT ') for x in runs[0]))

if __name__=='__main__': review(Path(sys.argv[1]))

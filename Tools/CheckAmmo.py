"""Verify every launched color against the loaded slots in a no-swap GBQA trace."""
import re
import sys
from pathlib import Path
from CheckPhysicsReplay import require

def verify(text):
    # PressureTouch supplies raw logcat, PressureResume supplies filtered events.
    text=re.sub(r'^.*?\bUnity\s*:\s*(?=SHOT level=|GB_AMMO )','',text,flags=re.M)
    slots=re.findall(r'GB_AMMO seq=(\d+) current=(\d+) next=(\d+) cursor=(\d+)',text)
    shots=re.findall(r'^SHOT level=\d+ seed=(\d+) seq=(\d+) color=(\d+) ',text,re.M)
    require(len(slots)==len(shots)>=2,'missing shot or ammo snapshots')
    for i,((turn,current,reserve,cursor),(seed,seq,color)) in enumerate(zip(slots,shots)):
        require(int(turn)==i+1 and turn==seq and seed==shots[0][0],('sequence',turn,seq,seed))
        require(current==color,('launched color',turn,current,color))
        if i:
            previous=slots[i-1]
            require(previous[2]==current and int(previous[3])+1==int(cursor),('reserve',previous,slots[i]))
    return len(slots)

if __name__=='__main__':
    for name in sys.argv[1:]:
        print(Path(name).name,verify(Path(name).read_text()),'consecutive loaded, reserve and launched colors verified')

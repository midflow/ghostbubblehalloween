"""Validate observed Android casts, never count an inventory screenshot as resolution."""
import csv
from itertools import combinations_with_replacement
from pathlib import Path
import re
import sys
from PIL import Image

def check(folder):
    names = 'pumpkin_bomb witch_rocket thunder_spell rainbow_orb ghost_orb inferno_ball'.split()
    rows = []
    for a,b in combinations_with_replacement(range(1,7),2):
        key = f'{a}{b}'
        lines = (folder/f'{key}.log').read_text().splitlines()
        ready = f'PAIR_READY {key} special_{names[a-1]} special_{names[b-1]}'
        shot = [line for line in lines if line.startswith('GB06_SHOT')]
        if len(shot)!=1 or any('Exception:' in line or 'TIMEOUT' in line or 'Error:' in line for line in lines):
            raise ValueError(key)
        hit = re.fullmatch(r'GB06_SHOT 1 (\d+) ([A-F0-9]{8}) (\d+) (Ready|Win) (\d+)',shot[0])
        if not hit or hit[2]=='6A43DE41':
            raise ValueError(shot)
        events = ['GB06_BOARD christmas 1729 6A43DE41', ready,'D1_AMMO 1 2 2 2',shot[0],
                  f'PAIR_DONE {key} target={hit[1]} pulse=clean']
        if any(lines.count(ev)!=1 for ev in events) or sorted(events,key=lines.index)!=events:
            raise ValueError(lines)
        for state in ('ready','result'):
            with Image.open(folder/f'{key}-{state}.png') as im:
                if im.size!=(720,1280):
                    raise ValueError(im.size)
                im.verify()
        rows.append((key,names[a-1],names[b-1],*hit.groups()))
    with (folder/'matrix.csv').open('w',newline='') as f:
        writer=csv.writer(f)
        writer.writerow(('case','first','second','target','fingerprint','scoreAtResolution','phase','coinsAtResolution'))
        writer.writerows(rows)
    print(len(rows),'unique Android pairs,',sum(r[-2]=='Win' for r in rows),'win transitions')

if __name__=='__main__':
    check(Path(sys.argv[1]))

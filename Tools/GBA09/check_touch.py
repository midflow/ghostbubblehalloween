"""Offline comparison of emulator receipts with a projected Unity trace."""
import csv
import json
import math
import sys
from pathlib import Path

def require(ok,reason):
    if not ok:
        raise ValueError(reason)

def load(folder):
    with (folder/'touch.csv').open() as f:
        touch=list(csv.DictReader(f))
    with (folder/'logs/0-0.csv').open() as f:
        reference,=csv.DictReader(f)
    moves=[r.split(',') for r in reference['inputs'].split('|')]
    require(len(touch)==len(moves)==int(reference['shots']) and reference['result']=='Win','Missing turns')
    return reference,moves,touch

def verify(folder,anchors,log):
    reference,moves,touch=load(folder)
    a=json.loads(anchors.read_text())
    stage=reference['stage']
    require(a['seed']==int(reference['seed']) and a['theme']=='lunar_new_year','Wrong attempt')
    require(a['safeArea']==[0,0,a['width'],a['height']],'Insets require another layout')
    lines=log.read_text().splitlines()
    require([l for l in lines if l.startswith('GB06_BOARD ')]==
            [f"GB06_BOARD lunar_new_year {reference['seed']} {moves[0][4]}"],'Opening board')
    shots=[l.split() for l in lines if l.startswith('GB06_SHOT ')]
    details=[l.split() for l in lines if l.startswith('G09_TOUCH ')]
    require(len(shots)==len(details)==len(touch),'Missing or duplicate receipts')
    for i,(move,t,shot,detail) in enumerate(zip(moves,touch,shots,details),1):
        require([t[k] for k in ['turn','angle','swap','mask','before','cell','banks','after','result']]==
                [str(i),*move[0:3],*move[4:8],move[-1]],f'Reference {i}')
        if i==1:
            for actual,key in [(a['current']['x'],'origin_x'),(a['current']['y'],'origin_y'),
                  (a['pixelsPerWorldUnit'],'ppu'),((a['current']['y']-a['top'])/a['pixelsPerWorldUnit'],'rail_distance')]:
                require(abs(actual-float(t[key]))<.002,'Geometry '+key)
        x,y=int(t['x']),int(t['y'])
        angle=math.degrees(math.atan2(x-float(t['origin_x']),float(t['origin_y'])-y))
        require(0<x<a['width'] and 0<y<a['height'] and abs(angle-float(t['pixel_angle']))<.002 and
                float(t['margin'])>=.25,f'Pixel conversion {i}')
        require(detail==['G09_TOUCH',stage,str(i),move[4],move[6],move[3],move[9]],f'Prior state, banks, color or spells at {i}: {detail}')
        require(len(shot)==7 and shot[1:4]==[str(i),move[5],move[7]] and shot[5]==move[-1],
                f'Attachment, hash or phase at {i}: {shot}')
    print(f"Tết {stage} seed {a['seed']} {a['width']}x{a['height']}: {len(shots)} receipts matched through Win")

if __name__=='__main__':
    verify(*map(Path,sys.argv[1:]))

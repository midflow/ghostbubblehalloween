"""Validate narrow QA traces without publishing videos or input sequences."""
import csv, itertools, json, re, sys
from collections import Counter
from pathlib import Path
from PIL import Image

def check(ok,reason):
    if not ok:raise ValueError(reason)

def rows(p):
    with p.open() as f:return list(csv.DictReader(f))

def pairs(d):
    names=['','pumpkin_bomb','witch_rocket','thunder_spell','rainbow_orb','ghost_orb','inferno_ball']
    for a,b in itertools.combinations_with_replacement(range(1,7),2):
        key=f'{a}{b}'
        log=(d/'pairs'/(key+'.log')).read_text().splitlines()
        check(len(log)==3 and log[0]=='GB06_BOARD lunar_new_year 1729 6A43DE41' and
              log[1]==f'PAIR_READY {key} special_{names[a]} special_{names[b]}' and
              re.fullmatch(f'PAIR_DONE {key} target=[0-9]+ pulse=clean',log[2]),key)
        with Image.open(d/'pairs'/(key+'.png')) as image:
            check(image.size==(720,1280),key)
            image.verify()
    print('21 unique combinations: loaded both sprites, consumed the pair, changed the board and cleared pulse')

def cups(d):
    data=json.loads((d/'anchors.json').read_text())
    cups=data['cups']
    check(len(cups)==5 and data['theme']=='lunar_new_year','cup count')
    for i,c in enumerate(cups):
        check(c['id']==i and c['sprite']=='cup_front','cup identity')
        check(not i or c['mouth']['x']>cups[i-1]['mouth']['x'],'cup order')
    trace=(d/'cup.log').read_text().splitlines()
    check(not any('Exception:' in s or 'Error:' in s or 'stale' in s for s in trace),'cup failure')
    check(Counter(x for x in trace if x.startswith('GB06_CATCH '))==
          Counter({f'GB06_CATCH {i} {v}':(6 if i==2 else 4) for i,v in enumerate([100,500,1000,500,100])}),'lane counts')
    for i in (0,1):
        check(f'GB06_FIXTURE speed={i} scoreBefore=0 scoreAfter=0' in trace,'extra payout')
    print('22 drops, 5 lanes, visual fixture left the board score unchanged')

def screens(d):
    names={k:(720,1280) for k in ('settings-en','settings-vi','tet-en','vi-reopen',
                                  'pause','resume','help-en','map-0','map-1','map-2',
                                  'journal1','journal2','journal3','start-6','start-12','start-18')}
    for size,lang,page in itertools.product([(720,1600),(540,1260)],('en','vi'),
                                             ('home','map','boss','help','pause','stage')):
        names[f'{lang}-{size[0]}-{page}']=size
    for name,size in names.items():
        with Image.open(d/'screens'/(name+'.png')) as image:
            check(image.size==size and image.format=='PNG',name)
            image.verify()
    print(len(names),'screenshots checked for PNG integrity and dimensions only')

def videos(d):
    lengths={5:7,6:10,12:13,17:14,18:16}
    decoded={row.split()[0]:float(row.split()[1]) for row in (d/'decoded.txt').read_text().splitlines()}
    check(len(decoded)==10,'missing recordings')
    for stage,n in lengths.items():
        for kind in ['win',{6:'early',18:'late'}.get(stage,'diverge')]:
            tag=f'{stage}-{kind}'
            video=d/'video'/(tag+'.mp4')
            check(video.stat().st_size>0 and decoded[video.name]>n,tag)
            trace=rows(video.with_suffix('.csv'))
            check(len(trace)==n,tag)
            for turn,row in enumerate(trace,1):
                pattern=f'G09_SHOT {stage} turn={turn} remaining=([0-9]+) end={turn==n}'
                receipt=re.fullmatch(pattern,row['receipt'])
                check(receipt,(tag,turn))
                left=int(receipt[1])
                check(left>=n-turn and (kind!='win' or left==n-turn),tag)
                if kind=='early' and turn==1:check(left==n,'first miss')
                if kind=='late' and turn==n-1:check(left==1,'late miss')
            check((left==0)==(kind=='win'),tag)
    print('10 videos with turn-by-turn receipts and actual terminal outcomes')

if __name__=='__main__':
    d=Path(sys.argv[1])
    for category in (sys.argv[2:] or ['videos','cups','pairs','screens']):
        {'videos':videos,'cups':cups,'pairs':pairs,'screens':screens}[category](d)

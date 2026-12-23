"""Check Android state and logical parity independently of the screenshot gallery."""
import itertools, json, re, sys
from pathlib import Path
from collections import Counter
from PIL import Image

root = Path(sys.argv[1])


def require(ok, name):
    if not ok:
        raise ValueError(name)


def lines(path):
    data = path.read_text().splitlines()
    require(not any('Exception:' in x or 'Error:' in x for x in data), path)
    return data


def check_same(a,b,ignore):
    require(a.keys()==b.keys(),'snapshot schema')
    for key in a.keys()-ignore:
        require(a[key]==b[key], key)


def screens():
    p=root/'screens'
    for lang,size in itertools.product(('en','vi'),('720x1280','720x1600','960x1280')):
        frames=[]
        for theme in ('original','christmas'):
            name=f'{theme}-{lang}-{size}'
            f=json.loads((p/(name+'.json')).read_text())
            require((f['theme'],f['language'],f['seed'])==(theme,lang,1729),name)
            require(len(f['cups'])==5 and len(f['cells'])==22,name)
            require((p/(name+'.txt')).read_text().strip()==f'GB06_BOARD {theme} 1729 6A43DE41',name)
            states=['home','game','pause']
            if size=='720x1280':
                states+=['map','collection','shop']
            for state in states:
                with Image.open(p/(name+'-'+state+'.png')) as image:
                    require(image.size==(f['width'],f['height'])==tuple(map(int,size.split('x'))),name)
                    image.verify()
            frames.append(f)
        a,b=frames
        check_same(a,b,{'theme','shooter','cups'})
        for left,right in zip(a['cups'],b['cups']):
            check_same(left,right,{'catchPoint','mouth','sprite'})
        print(lang,size,'equal board, walls, ammunition anchors, controls, safe area and lane ownership')


def pairs():
    wins=[]
    for a,b in itertools.combinations_with_replacement(range(1,7),2):
        key=str(a)+str(b)
        rows=lines(root/'pairs'/(key+'.log'))
        require(rows[0]=='GB06_BOARD christmas 1729 6A43DE41',key)
        ready,=[x for x in rows if x.startswith('PAIR_READY ')]
        require(ready.startswith('PAIR_READY '+key+' special_') and ready.count('special_')==2,key)
        shot,=[x for x in rows if x.startswith('GB06_SHOT ')]
        _,sequence,target,state,score,phase,_=shot.split()
        require(sequence=='1' and state!='6A43DE41' and int(target)>=0,key)
        require(rows.count(f'PAIR_DONE {key} target={target} pulse=clean')==1,key)
        if phase=='Win':
            wins.append(key)
    print('Android controlled inventory + real swipe, 21/21 pairs. Immediate wins',wins)


def replay():
    p=root/'parity'
    shots=[]
    for theme in ('original','christmas'):
        rows=lines(p/(theme+'.log'))
        require(rows[0]==f'GB06_BOARD {theme} 1729 6A43DE41',theme)
        shots.append([x for x in rows if x.startswith(('GB06_SHOT ','GB06_CATCH '))])
        drops=lines(p/(theme+'-cups.log'))
        counts=Counter(x for x in drops if x.startswith('GB06_CATCH '))
        require(counts==Counter({'GB06_CATCH 0 100':4,'GB06_CATCH 1 500':4,
                                'GB06_CATCH 2 1000':6,'GB06_CATCH 3 500':4,
                                'GB06_CATCH 4 100':4}),theme)
        for i in (0,1):
            require(f'GB06_FIXTURE speed={i} scoreBefore=0 scoreAfter=0' in drops,theme)
    require(shots[0]==shots[1] and sum(x.startswith('GB06_SHOT ') for x in shots[0])==4,'replay divergence')
    print('Replay level 7 matched, including credited drops. Last impact',shots[0][-1])
    print('Visual-only fixture credited no gameplay points, 22 drops per theme across 5 lanes.')


if __name__=='__main__':
    screens()
    pairs()
    replay()

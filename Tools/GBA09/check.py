"""Compare Tết content, genuine Unity inputs, replay results and private reference inventory."""
from pathlib import Path
from Seals.catalog import regular
import csv, json, sys, re
from tet_art import DOC, ROOT, check, inspect_png

def check_layouts():
    layouts=set()
    cells_path=ROOT/'Assets/SweetHalloween/Resources'
    regular={line.split()[-1] for p in ['ModeBoards','PressureStages'] for line in (cells_path/(p+'.txt')).read_text().splitlines() if line.strip()}
    for stage,line in enumerate((cells_path/'Tet2027.txt').read_text().splitlines(),1):
        mode,tier,index,goals,rows=line.split()
        board=rows.replace('/','')
        check(rows not in regular and rows not in layouts and int(index)==stage,'repeated layout '+index)
        check((mode=='Boss')==(stage%6==0),'boss placement')
        check(all(len(row)==11 for row in rows.split('/')) and set(board)<=set('12345.'),'tiles')
        layouts.add(rows)
        cells={i for i,c in enumerate(board) if c!='.'}
        if mode in ('Rescue','Boss'):
            anchors=set(map(int,goals.split(',')))
            check(len(anchors)==3 and anchors<=cells,'cover')
        for parity in (0,1):
            todo=[i for i in cells if i<11]
            seen=set(todo)
            while todo:
                i=todo.pop()
                y,x=divmod(i,11)
                side=1 if (y+parity)%2 else -1
                for dx,dy in ((1,0),(-1,0),(0,1),(0,-1),(side,1),(side,-1)):
                    j=i+dy*11+dx
                    if 0<=x+dx<11 and j in cells and j not in seen:
                        todo.append(j)
                        seen.add(j)
            check(seen==cells,'detached '+index)
    check(len(layouts)==18,'count')
    print('18 distinct connected layouts, 3 boss gates, no copies of standard mode boards')

def check_replay(root):
    def summary(name):
        path=root/name
        check(path.with_suffix('.exit').read_text().strip()=='0',name)
        log=path.with_suffix('.txt').read_text().splitlines()
        check('CAMPAIGN_SMOKE result=0' in log and not any(s.startswith('CONTACT_DRIFT') for s in log),name)
        counts=[tuple(map(int,m.groups())) for line in log if (m:=re.fullmatch(
            r'PRACTICE mode=\w+ stage=(\d+) level=\d+ sequence=(\d+) progress=\d+ target=\d+ result=Win',line))]
        check([i for i,n in counts]==list(regular) and min(n for i,n in counts)>=3,'earned victories')
        for i,n in counts:
            rows=[s.split()[-1] for s in log if s.startswith(f'WIN_STEP level={i} ')]
            check(rows==(root/f'host/Builds/WinSearch/60x2/{i:03}-1729.csv').read_text().splitlines() and
                len(rows)==n and rows[-1].endswith(',Win'),f'{i} shot trace mismatch')
        return counts
    found=summary('seek')
    check(found==summary('verify'),'replay')
    print('Unity 1729 • wins and replay verified',len(found),'shots',sum(n for i,n in found))
    print('Shots by stage',','.join(str(n) for i,n in found))

def check_art(design):
    contract=json.loads((DOC/'TET_CONTRACT.json').read_text())
    with (DOC/'PRODUCTION.csv').open() as file:
        csv_rows=list(csv.DictReader(file))
    check(len(csv_rows)==len(contract["assets"])==94,"metadata count")
    for row,state in zip(contract["assets"],csv_rows):
        check(row['slot']==state['slot'] and row['action']==state['action'] and row['batch']==state['batch'],'metadata')
        if row['source']=='GBA06D2':
            inspect_png(row,(design/'refs/tet'/(row['slot']+'.png')).read_bytes())
    check(len(list(design.rglob('*.png')))==79,'references')
    for f in DOC.glob('*.*'):
        if f.suffix in ('.md','.json','.csv'):
            check(f.read_bytes()==(design/f.name).read_bytes(),'stale '+f.name)
    print('49 bindings, 45 proposals, 79 private reference PNGs')

if __name__=='__main__':
    root=Path(sys.argv[1])
    check_layouts()
    check_replay(root/'solver')
    check_art(root/'Design')

"""Convert a regular Unity study win to guarded, offline pixel data in a fresh host."""
import csv
import shutil
import sys
from pathlib import Path
from study import stage, run, seeds
from Seals.catalog import regular

def replace(path,old,new):
    s=path.read_text()
    if s.count(old)!=1:raise ValueError(old)
    path.write_text(s.replace(old,new))

def project(root,trace,n,seed,policy,width,height):
    root=root.resolve()
    if not root.is_relative_to(Path('Builds/G09').resolve()) or root.exists():
        raise ValueError('New output under Builds/G09 required')
    if n not in regular or not 480<=width<=height<=4096:
        raise ValueError('Expected regular board and portrait pixels')
    root.mkdir()
    host=root/'0'
    stage(host)
    game=host/'Assets/SweetHalloween'
    driver=game/'Editor/UnityWinSearch.cs'
    viewport=game/'Scripts/GUI/PortraitViewport.cs'
    shutil.copyfile(Path(__file__).with_name('PortraitTrace.cs'),driver.with_name('PortraitTrace.cs'))
    (host/'screen.txt').write_text(f'{width} {height}')
    # Offline QA only. Supply the full-safe-area emulator viewport through the real layout code.
    replace(viewport,'var size = new Vector2Int(Screen.width, Screen.height);\n        Rect safeArea = Screen.safeArea;',
            f'var size = new Vector2Int({width},{height});\n        Rect safeArea = new Rect(0,0,size.x,size.y);')
    if trace==Path('plan'):
        # Some original shots have no stable equivalent after the viewport changes.
        # A new plan must stay separate from exact ports of an existing recording.
        run(root,0,[(n,s,p) for s in seeds for p in (11,10)])
        return
    with trace.open() as f:
        row,=[r for r in csv.DictReader(f) if (int(r['stage']),int(r['seed']),int(r['policy']))==(n,seed,policy)]
    if row['result']!='Win':raise ValueError('Expected a winning study trace')
    moves=row['inputs'].split('|')
    (host/'moves.txt').write_text('\n'.join(moves)+'\n')
    replace(driver,'plan = Choose(game,loaded,reserve);','''var reference=File.ReadAllLines("moves.txt")[Rows.Count].Split(',');
                plan=(int.Parse(reference[0]),int.Parse(reference[1]),int.Parse(reference[2]));''')
    replace(driver,'TryLaunch(Aim(loaded,angle))','TryLaunch(ray)')
    # CONTACT_PLAN must report the projected physics result, not a stale heuristic.
    replace(driver,'        if (Audit)\n        {\n            if (Verify)',
            '''        var ray=PortraitTrace.Project(game,loaded,Rows.Count+1,File.ReadAllLines("moves.txt")[Rows.Count],out predicted,out walls);
        if (Audit)
        {
            if (Verify)''')
    run(root,0,[(n,seed,policy)])
    path=root/'logs/0-0'
    with path.with_suffix('.csv').open() as f:
        actual,=csv.DictReader(f)
    if row!=actual:raise ValueError('Unexpected per-turn controller result')
    lines=[v[9:] for v in path.with_suffix('.log').read_text().splitlines() if v.startswith('PORTRAIT ')]
    if len(lines)!=len(moves):raise ValueError('Missing touch evidence')
    with (root/'touch.csv').open('w') as f:
        writer=csv.writer(f,lineterminator='\n')
        writer.writerow('turn angle nominal_cell pixel_angle margin x y origin_x origin_y ppu rail_distance swap mask before cell banks after result'.split())
        for i,(line,move) in enumerate(zip(lines,moves),1):
            cols=move.split(',')
            if int(line.split(',')[0])!=i:raise ValueError('Turn order')
            writer.writerow(line.split(',')+cols[1:3]+cols[4:8]+[cols[-1]])
if __name__=='__main__':
    project(Path(sys.argv[1]),Path(sys.argv[2]),*map(int,sys.argv[3:]))

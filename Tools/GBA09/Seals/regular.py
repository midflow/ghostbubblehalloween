"""Replay the eleven classic stages with real Unity inputs. No fixture in Resources."""
from pathlib import Path
import os, sys, subprocess, csv

root=Path(sys.argv[1]).resolve()
assert root.is_relative_to(Path('Builds/G09').resolve())
seeds=(1729,17,97,509,2027,7919)
from catalog import regular as ids
driver=Path('Tools/GBA09/prove.py')
rows=[]
for seed in seeds:
    old=Path('Builds/G09')/('solver' if seed==1729 else 'next/full')/'host/Builds/WinSearch/60x2'
    if len(sys.argv)>2: old=Path(sys.argv[2])
    assert all((old/f'{n:03}-{seed}.csv').is_file() for n in ids)
    tag=f'replay-{seed}'
    code=subprocess.call([sys.executable,'-B',str(driver),str(root),tag,str(old.resolve()),*map(str,ids)],env=dict(os.environ,TET_SEED=str(seed)))
    log=(root/(tag+'.txt')).read_text().splitlines()
    assert code==0 and 'CAMPAIGN_SMOKE result=0' in log and not any(l.startswith('CONTACT_DRIFT') for l in log),tag
    for n in ids:
        steps=[l.split()[-1] for l in log if l.startswith(f'WIN_STEP level={n} ')]
        assert steps==(old/f'{n:03}-{seed}.csv').read_text().splitlines() and steps[-1].endswith(',Win')
        rows.append([seed,n,len(steps),steps[-1].split(',')[-2]])
with (root/'regular.csv').open('w') as f:
    w=csv.writer(f,lineterminator='\n')
    w.writerow(['seed','stage','shots','left'])
    w.writerows(rows)

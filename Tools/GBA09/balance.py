"""Same seed, fresh Unity process per strategy. Keep genuine losses as failures in raw evidence."""
from Seals.catalog import regular
from pathlib import Path
import os,sys,subprocess
seeds=(17,97,509,2027,7919)
root=Path(sys.argv[1]).resolve()
assert root.is_relative_to(Path('Builds/G09').resolve())
policy=sys.argv[2]
assert policy in ('full','restricted','swap')
control=policy!='full'
out=root/policy
levels=list(regular)
def run(seed,name,ids,strategy):
    tag=f'{seed}-{name}'
    log=out/(tag+'.txt')
    if not log.exists():
        code=subprocess.call([sys.executable,'-B',str(Path(__file__).with_name('prove.py')),str(out),tag,str(strategy),*map(str,ids)],
            env=dict(os.environ,TET_SEED=str(seed),TET_POLICY=policy))
    rows=log.read_text().splitlines()
    results=[dict(x.split('=') for x in r.split()[1:]) for r in rows if r.startswith('PRACTICE ')]
    assert [int(r['stage']) for r in results]==ids and not any('CONTACT_DRIFT' in x for x in rows),tag
    assert all(r['result'] in ('Lose','Win') for r in results)
    lost=[int(r['stage']) for r in results if r['result']=='Lose']
    status=int(bool(lost))
    assert f'CAMPAIGN_SMOKE result={status}' in rows and int(log.with_suffix('.exit').read_text())==status
    for r in results:
        n=int(r['stage'])
        moves=[x.split()[-1] for x in rows if x.startswith(f'WIN_STEP level={n} ')]
        assert len(moves)==int(r['sequence']) and moves[-1].endswith(','+r['result'])
        if control: assert all(t.split(',')[2]=='0' and (policy=='swap' or t.split(',')[1]=='0') for t in moves)
        if name=='verify': assert moves==(strategy/f'{n:03}-{seed}.csv').read_text().splitlines()
    print(tag,'lost',lost,flush=True)
    return lost

failed=[]
for seed in seeds:
    lost=run(seed,'primary',levels,2)
    if control:continue
    for attempt in (0,4,11):
        if lost:lost=run(seed,'alt'+str(attempt),lost,attempt)
    failed.extend((seed,n) for n in lost)
    folder=out/'host/Builds/WinSearch/60x2'
    won=[n for n in levels if n not in lost]
    if won and run(seed,'verify',won,folder):raise ValueError('Replay failed')
if not control:print('Unsolved',failed)
sys.exit(int(bool(failed)))

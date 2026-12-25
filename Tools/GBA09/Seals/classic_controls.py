"""First-try policies for the 11 unchanged Tết stages. Losses stay in source logs."""
import csv, os, sys, subprocess
from pathlib import Path
from catalog import regular

root=Path(sys.argv[1]).resolve()
assert root.is_relative_to(Path('Builds/G09').resolve()) and not root.exists()
driver=Path('Tools/GBA09/prove.py')
for name in sys.argv[2:]:
    base=root/name
    base.mkdir(parents=True)
    summaries=[]
    for seed in (1729,17,97,509,2027,7919):
        tag=str(seed)
        code=subprocess.call([sys.executable,'-B',str(driver),str(base),tag,str(seed%17+1),*map(str,regular)],
                             env=dict(os.environ,TET_SEED=tag,TET_POLICY=name))
        log=(base/(tag+'.txt')).read_text().splitlines()
        assert not any(x.startswith('CONTACT_DRIFT') for x in log)
        results=[dict(p.split('=') for p in x.split()[1:]) for x in log if x.startswith('PRACTICE ')]
        assert [int(r['stage']) for r in results]==list(regular),(name,seed,'incomplete')
        lost=int(any(r['result']=='Lose' for r in results))
        assert code==lost and f'CAMPAIGN_SMOKE result={lost}' in log
        for r in results:
            n=int(r['stage'])
            seq=[x.split()[-1].split(',') for x in log if x.startswith(f'WIN_STEP level={n} ')]
            assert len(seq)==int(r['sequence'])
            if r.get('terminal')=='time':
                assert r['result']=='Lose' and r['mode']=='TimeAttack' and seq[-1][-1]=='Ready'
                assert any(line.startswith('GB_END mode=TimeAttack ') and 'reason=time ' in line
                           for line in (base/(tag+'.log')).read_text().splitlines())
            else:assert seq[-1][-1]==r['result']
            if name=='noSwap':assert all(x[1]=='0' for x in seq)
            if name=='noSpecial':assert all(x[2]=='0' for x in seq)
            summaries.append([seed,n,name,r['result'],r['sequence']])
    with (base/'outcomes.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n')
        w.writerow(['seed','stage','policy','result','shots'])
        w.writerows(summaries)

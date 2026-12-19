"""Reopen a fresh Unity host for previously observed pressure routes. Never run the search."""
from pathlib import Path
import sys,csv,re
from ProbePractice import prepare,require
from VerifyPractice import execute
from ScoreParity import trace

def replay(root):
    with Path('Tools/Campaign/PressureInputs.csv').open() as stream:
        pins=list(csv.reader(stream))[1:]
    require(len(pins)==936,'unexpected pressure pin count')
    out=root/'replay'
    host=prepare(out)
    if '--historical-ammo' in sys.argv:
        from LegacyAmmo import install
        install(host)
    for mode in ('TimeAttack','ClearAll'):
        routes=out/mode
        routes.mkdir()
        for seed in (1729,42,2026):
            name=f'{mode}-{seed}'
            original=root/'full'/(name+'.txt')
            reference=original.read_text().splitlines()
            events=original.with_suffix('.events').read_text().splitlines()
            run=[r for r in pins if r[0]==mode and int(r[2])==seed]
            require([int(r[4]) for r in run]==[int(s.split('tick=')[1].split()[0]) for s in events
                    if s.startswith('GB_PRESSURE ')],'changed release ticks')
            for level in range(1,21):
                rows=[s.split()[-1] for s in reference if s.startswith(f'WIN_STEP level={level} ')]
                require(rows==[','.join(r[5:]) for r in run if int(r[1])==level],'changed pinned inputs')
                require(rows and rows[-1].endswith(',Win'),'not a winning route')
                (routes/f'{level:03}-{seed}.csv').write_text('\n'.join(rows)+'\n')
            log=out/(name+'.log')
            rc=execute(host,log,mode,list(range(1,21)),['-campaignNoBoosts','-verifyWins','-winFolder',str(routes)],seed)
            lines=log.read_text(errors='replace').splitlines()
            require(rc==0 and not any(s.startswith('WIN_PLAN ') or 'Exception:' in s for s in lines),'verification failed')
            actual=[s for s in lines if s.startswith(('GB_PRESSURE ','GB_RUNE ','GB_DROP ','GB_END ','SCORE_STEP '))]
            log.with_suffix('.events').write_text('\n'.join(actual)+'\n')
            if '--historical-ammo' in sys.argv:
                # PRODUCT-15 added the occupied count after the entire old event.
                # Retain raw lines in .events. Require every original field and hash.
                lines=[re.sub(r' occupied=\d+$','',s) if s.startswith('GB_DROP ') else s for s in lines]
            for prefix in ('WIN_STEP ','SCORE_STEP ','GB_PRESSURE ','GB_DROP ','GB_END ','GB_RUNE '):
                source=reference if prefix=='WIN_STEP ' else events
                require([s for s in source if s.startswith(prefix)]==[s for s in lines if s.startswith(prefix)],name+' drift '+prefix)
            print(name,len(trace(lines)),'steps, matched inputs, boards, ticks, runes, results and scores',flush=True)

if __name__=='__main__':
    replay(Path(sys.argv[1]).resolve())

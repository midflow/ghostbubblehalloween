"""Additional seeds for modes whose production shot queue varies. Run after VerifyPractice."""
import re,sys
from pathlib import Path
from VerifyPractice import execute,collect,require

def run(root):
    host = root/'host'
    out = root/'extra-seeds'
    out.mkdir()
    ids = list(map(int,re.findall(r'^        \((\d+),',(host/'Assets/SweetHalloween/Scripts/Specials/ChallengeRules.cs').read_text(),re.M)))
    require(len(ids)==len(set(ids))==30,'Layout changed')
    summary = []
    passed = True
    for seed in (42,2026):
        for mode, levels in [('Rescue',ids),('Boss',ids[:15])]:
            routes = {}
            key = f'{mode}-{seed}'
            for strategy in (0,3,6):
                missing = [i for i in levels if i not in routes]
                if not missing: break
                path = out/f'{key}-search{strategy}.log'
                execute(host,path,mode,missing,['-seekWins','-strategy',str(strategy),'-searchAttempts','3'],seed)
                require(collect(path.with_suffix('.txt'),ids,routes)==set(missing),'Incomplete discovery')
            inputs = out/key
            inputs.mkdir()
            for level,steps in routes.items():
                (inputs/f'{level:03}-{seed}.csv').write_text('\n'.join(steps)+'\n')
            log = out/f'{key}-replay.log'
            found = [i for i in levels if i in routes]
            require(found and not execute(host,log,mode,found,['-verifyWins','-winFolder',str(inputs)],seed),'Replay failed')
            replayed = {}
            collect(log.with_suffix('.txt'),ids,replayed)
            require(replayed==routes,'Route mismatch')
            missing = [i+1 for i,level in enumerate(levels) if level not in routes]
            summary.append(f'{mode} seed {seed} verified {len(routes)}/{len(levels)}, {sum(map(len,routes.values()))} shots, unproven {missing}')
            (out/'summary.txt').write_text('\n'.join(summary)+'\n')
            print(summary[-1],flush=True)
            passed &= not missing
    return passed

if __name__=='__main__':
    sys.exit(0 if run(Path(sys.argv[1]).resolve()) else 1)

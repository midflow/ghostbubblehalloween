"""Check the two additional standard seeds on Rescue 10. Precision stays at 1729."""
from VerifyPractice import execute,collect,require
from pathlib import Path
import sys,re

def run(root):
    host = root/'host'
    out = root/'rescue-seeds'
    out.mkdir()
    ids = list(map(int,re.findall(r'^        \((\d+),',(host/'Assets/SweetHalloween/Scripts/Specials/ChallengeRules.cs').read_text(),re.M)))
    require(len(ids)==len(set(ids))==30,'Layout changed')
    level = ids[9]
    summary = []
    for seed in (42,2026):
        path = out/f'search-{seed}.log'
        code = execute(host,path,'Rescue',[level],['-seekWins','-searchAttempts','3'],seed)
        routes = {}
        require(collect(path.with_suffix('.txt'),ids,routes)=={level},'Missing case')
        if not routes:
            summary.append(f'Rescue 10 seed {seed} unproven, exit {code}')
            continue
        require(not code,'Search failed')
        inputs = out/str(seed)
        inputs.mkdir()
        (inputs/f'{level:03}-{seed}.csv').write_text('\n'.join(routes[level])+'\n')
        log = out/f'replay-{seed}.log'
        require(not execute(host,log,'Rescue',[level],['-verifyWins','-winFolder',str(inputs)],seed),'Replay failed')
        replayed = {}
        collect(log.with_suffix('.txt'),ids,replayed)
        require(replayed==routes,'Route mismatch')
        summary.append(f'Rescue 10 seed {seed} verified, {len(routes[level])}/15 shots')
    (out/'summary.txt').write_text('\n'.join(summary)+'\n')
    print(*summary,sep='\n')
    return all('verified' in line for line in summary)

if __name__=='__main__':
    sys.exit(0 if run(Path(sys.argv[1]).resolve()) else 1)

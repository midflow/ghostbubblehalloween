"""Archive current-rule campaign and pressure traces only after fresh Unity verification."""
import re, sys
from pathlib import Path
from CheckPhysicsReplay import require

def export(root):
    output=Path('Tools/Campaign')
    header='mode,stage,seed,turn,tick,angle,swap,mask,color,before,cell,banks,after,targets,inventory,left,phase'
    for family in ('Campaign','Pressure'):
        rows=[header]
        if family=='Campaign':
            folder=root/'stable'
            require((root/'current-final.exit').read_text().strip()=='0','campaign')
            groups=[('Campaign',1729,p) for p in sorted(folder.glob('replay*.log'))+[folder/'verified/replay.log']]
        else:
            folder=root/'stable-pressure'
            require((root/'stable-pressure.exit').read_text().strip()=='0','pressure')
            groups=[(mode,seed,folder/f'{mode}-{seed}-replay.log')
                    for mode in ('TimeAttack','ClearAll') for seed in (1729,42,2026)]
        seen=set()
        for mode,seed,source in groups:
            require(source.with_suffix('.exit').read_text().strip()=='0',str(source))
            text=source.read_text(errors='replace')
            require('CAMPAIGN_SMOKE result=0' in text and 'CONTACT_DRIFT' not in text and 'WIN_PLAN ' not in text,'unexpected trace')
            ticks=iter(re.findall(r'^GB_PRESSURE .*? tick=(\d+)',text,re.M))
            for match in re.finditer(r'^WIN_STEP level=(\d+) turn=(\d+) (\S+)',text,re.M):
                level,turn,row=match.groups()
                tick='' if family=='Campaign' else next(ticks)
                key=(mode,seed,level)
                require(key not in seen,'duplicate route')
                if row.endswith(',Win'): seen.add(key)
                rows.append(f'{mode},{level},{seed},{turn},{tick},{row}')
            require(next(ticks,None)==None,'extra ticks')
        require(len(seen)==(150 if family=='Campaign' else 120),'missing routes')
        (output/f'Stable{family}.csv').write_text('\n'.join(rows)+'\n')
        print(family,len(seen),len(rows)-1)
if __name__=='__main__': export(Path(sys.argv[1]))

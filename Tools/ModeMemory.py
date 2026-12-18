"""Take matched process samples at mode entry on disposable GBQA. No phone control."""
from ModeWins import shell,require
import re
def capture(root,mode):
    pkg='com.midflow.ghostbubblehalloween'
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','GBQA only')
    info=shell('dumpsys','meminfo',pkg)
    (root/(mode+'-pss.txt')).write_text(summary(info))

def summary(info):
    # Android may expose absolute swap instead of proportional swap.
    # Preserve the label so consumers cannot compare unlike counters.
    swap='TOTAL SWAP PSS' if 'TOTAL SWAP PSS:' in info else 'TOTAL SWAP (KB)'
    fields=['TOTAL PSS','Graphics','Native Heap','Java Heap','Code','Private Other',swap]
    lines=[]
    for key in fields:
        match=re.search(r'\b'+re.escape(key)+r':\s+(\d+)',info)
        require(match,'missing '+key)
        lines.append(key+': '+match[1])
    return '\n'.join(lines)+'\n'

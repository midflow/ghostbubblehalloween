"""Take matched process samples at mode entry on disposable GBQA. No phone control."""
from ModeWins import shell,require
import re
def capture(root,mode):
    pkg='com.midflow.ghostbubblehalloween'
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','GBQA only')
    info=shell('dumpsys','meminfo',pkg)
    fields=['TOTAL PSS','Graphics','Native Heap','Java Heap','Code','Private Other','TOTAL SWAP PSS']
    lines=[]
    for key in fields:
        match=re.search(r'\b'+key+r':\s+(\d+)',info)
        require(match,'missing '+key)
        lines.append(key+': '+match[1])
    (root/(mode+'-pss.txt')).write_text('\n'.join(lines)+'\n')

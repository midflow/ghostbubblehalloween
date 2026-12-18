"""Read-only sampling of the internal control. Does not install, launch or inject input."""
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import time

PKG='com.midflow.ghostbubblehalloween'

TARGET=['-d']

def shell(*args):
    return subprocess.check_output([os.environ['ANDROID_HOME']+'/platform-tools/adb',
           *TARGET,'shell',*args],text=True,timeout=12).strip()

def grouped(text):
    totals={}
    group=None
    for line in text.splitlines():
        if re.match('^[a-f0-9]+-[a-f0-9]+ ',line):
            parts=line.split(maxsplit=5)
            name=parts[5] if len(parts)>5 else ''
            group='other'
            for token,label in [('libil2cpp.so','il2cpp'),('libunity.so','unity'),('.so','other-so'),
                                ('dalvik','dalvik'),('scudo','scudo'),('libc_malloc','malloc'),
                                ('[stack','stack'),('.apk','apk'),('[anon','anon-tagged')]:
                if token in name:
                    group=label
                    break
            if not name:
                group='unnamed'
        elif group and line.startswith(('Pss:', 'Private_Dirty:', 'SwapPss:', 'Rss:')):
            counter,value,*_=line.split()
            item=totals.setdefault(group,{})
            item[counter[:-1]]=item.get(counter[:-1],0)+int(value)
    if not totals:
        raise ValueError('no mapping totals')
    return totals

def run(path):
    path.mkdir()
    pid=shell('pidof',PKG)
    if not pid.isdigit():
        raise ValueError('process missing')
    seen=0
    started=time.monotonic()
    while time.monotonic()-started < 110:
        if PKG+'/' not in shell('dumpsys window | grep mCurrentFocus') or shell('pidof',PKG)!=pid:
            raise ValueError('not foreground or process changed')
        log=shell('logcat','-d','--pid='+pid,'-s','Unity:I')
        rows=re.findall(r'Unity\s*:\s*(GB_MEM [^\r\n]*)',log)
        if 'E Unity' in log or 'FATAL EXCEPTION' in log or 'GB_MEM rejected' in log:
            raise ValueError('runtime error')
        if len(rows)>seen:
            if len(rows)!=seen+1:
                raise ValueError('missed stage')
            seen+=1
            stage=rows[-1]
            print(stage,flush=True)
            (path/'events.txt').write_text('\n'.join(rows)+'\n')
            raw=shell('dumpsys','meminfo',pid)
            (path/f'{seen:02}.txt').write_text(raw[raw.index('** MEMINFO'):].split('Objects')[0])
            if 'dev=True' in stage and seen in [1,2,6,11]:
                data=grouped(shell('run-as',PKG,'cat',f'/proc/{pid}/smaps'))
                (path/f'{seen:02}.json').write_text(json.dumps(data,sort_keys=True,indent=2))
            if seen==11:
                return
        time.sleep(.4)
    raise TimeoutError('control did not complete')

if __name__=='__main__':
    if sys.argv[2:]==['--gbqa']:
        TARGET=['-s','emulator-5582']
        if shell('getprop','ro.boot.qemu.avd_name')!='GBQA':
            raise ValueError('expected disposable emulator')
    elif sys.argv[2:]:
        raise ValueError('unexpected options')
    run(Path(sys.argv[1]))

"""Read only the foreground game's memory. No input, screenshots or device identifiers."""
import argparse
import os
from pathlib import Path
import re
import statistics
import subprocess
import time

PKG='com.midflow.ghostbubblehalloween'

def sample(count,delay):
    adb=Path(os.environ['ANDROID_HOME'])/'platform-tools/adb'
    def shell(*args):
        return subprocess.check_output([str(adb),'-d','shell',*args],text=True,timeout=15)
    def foreground():
        return any(PKG+'/' in row for row in shell('dumpsys','activity','activities').splitlines()
                   if 'topResumedActivity' in row or 'mResumedActivity' in row)
    if not foreground():
        raise RuntimeError('Game must be foreground on the single USB phone')
    pid=shell('pidof',PKG).strip()
    if not pid.isdigit():
        raise RuntimeError('Expected one game process')
    values=[]
    print('sample,pss_kib,native_kib,graphics_kib,code_kib',flush=True)
    for n in range(count):
        if n: time.sleep(delay)
        if not foreground() or shell('pidof',PKG).strip()!=pid:
            raise RuntimeError('Foreground process changed')
        info=shell('dumpsys','meminfo',PKG)
        data=[]
        for field in ('TOTAL PSS','Native Heap','Graphics','Code'):
            match=re.search(r'^\s*'+field+r':\s+(\d+)',info,re.M)
            if not match:
                raise RuntimeError('Missing field '+field)
            data.append(int(match[1]))
        values.append(data[0])
        print(n+1,*data,sep=',',flush=True)
    print(f'PSS MiB min={min(values)/1024:.2f} median={statistics.median(values)/1024:.2f} max={max(values)/1024:.2f}')

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--count',type=int,default=10,choices=range(1,61))
    args=parser.parse_args()
    sample(args.count,1)

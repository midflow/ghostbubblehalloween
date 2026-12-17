"""Verify Graphics UI persistence and compositor size on disposable tall GBQA."""
from pathlib import Path
import re,sys,time
from ModeWins import adb, shell, tap, require

def run(root):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated GBQA only')
    out=root/'pressure-device'
    pkg='com.midflow.ghostbubblehalloween'
    def capture(label):
        (out/f'Graphics-{label}.png').write_bytes(adb('exec-out','screencap','-p'))
    def read():
        data=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        require(not re.search('E Unity|FATAL EXCEPTION|ANR in ',data),'runtime error')
        rows=re.findall(r'Unity\s*:\s*(GB_[^\r\n]*)',data)
        (out/f'Graphics-{label}.txt').write_text('\n'.join(rows)+'\n')
        return data
    def wait(tag):
        for n in range(45):
            if tag in read():return
            time.sleep(.6)
        capture(label+'-unexpected')
        raise ValueError(tag)
    shell('wm','size','1080x2400')
    try:
        for label,width in [('720',1080),('900',720),('Native',900),('restored',1080)]:
            shell('am','force-stop',pkg)
            shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity')
            pid=shell('pidof',pkg)
            wait(f'GB_PERF scene=menu render={width}x')
            if label=='restored':break
            tap(307,2194,1.6)
            wait('label=Settings ')
            tap(540,1752,1.5)
            wait('label=Graphics ')
            tap(540,{'720':1369,'900':1215,'Native':1061}[label],1.5)
            wait('label='+label+' ')
            capture(label)
        print('GBQA graphics selection and cold launches 1080 -> 720 -> 900 -> 1080')
    finally:
        shell('wm','size','reset')

if __name__=='__main__':run(Path(sys.argv[1]))

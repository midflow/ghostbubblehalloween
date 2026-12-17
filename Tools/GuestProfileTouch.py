"""Offline 720x1280 GBQA checks for local records, six groups and guest shop."""
from pathlib import Path
import re,sys,time
from ModeWins import adb,shell,tap,require

def run(root,guest,tall=False):
    require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated GBQA only')
    pkg='com.midflow.ghostbubblehalloween'
    out=root/('tall-vi' if tall else 'profile')
    out.mkdir(exist_ok=True)
    shell('am','force-stop',pkg)
    height=1600 if tall else 1280
    center=height//2
    shell('wm','size','720x'+str(height))
    shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity','--es','unity',"'-campaignSeed 1729'")
    time.sleep(3)
    pid=shell('pidof',pkg)
    require(pid.isdigit(),'startup')
    def log():
        raw=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        rows=re.findall(r'Unity\s*:\s*(GB_[^\r\n]*)',raw)
        (out/'events.txt').write_text('\n'.join(rows)+'\n')
        require('E Unity' not in raw and 'FATAL EXCEPTION' not in raw,'runtime exception')
        return rows
    def capture(name):
        (out/(name+'.png')).write_bytes(adb('exec-out','screencap','-p'))
    for _ in range(45):
        if any('GB_PERF scene=menu' in x for x in log()): break
        time.sleep(1)
    else: raise RuntimeError('menu timeout')
    time.sleep(2)
    if tall:
        tap(205,1429)
        tap(360,966)
        tap(360,1070)
        require(any('vi=True' in x for x in log()),'Vietnamese')
    tap(534,round(height*.893))
    tap(360,center+214)
    capture('profile')
    require('GB_PROFILE_PANEL records=6' in log(),'records')
    tap(360,center+255)
    for i in range(6):
        if i: tap(485,center+233)
        capture('group'+str(i))
        require([x for x in log() if x.startswith('GB_BADGES')][-1]=='GB_BADGES group='+str(i),'group')
    tap(360,center+336)
    require(log().count('GB_PROFILE_PANEL records=6')==2,'back to records')
    tap(360,center+342)
    tap(232,center+338)
    capture('shop')
    require(any(('label=Cửa hàng ' if tall else 'label=Shop ') in x for x in log()),'shop')
    if guest:
        tap(237,center+330)
        capture('guest')
        require(any(('label=Giá Play ' if tall else 'label=Play prices ') in x for x in log()),'guest catalog')
    print('Guest profile, six milestone pages, back and shop. SDK prices page checked:',guest)

if __name__=='__main__': run(Path(sys.argv[1]),'--guest' in sys.argv,'--tall-vi' in sys.argv)

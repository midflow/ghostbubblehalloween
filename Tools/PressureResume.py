"""Cold resume a real survival board after a two-row feed. No state editing."""
import re,sys,time
from pathlib import Path
from CheckAmmo import verify as verify_ammo
from ModeWins import adb, shell, tap, require
require(shell('getprop','ro.boot.qemu.avd_name')=='GBQA','isolated GBQA only')
out=Path(sys.argv[1])/'pressure-device'
rows=1 if '--odd' in sys.argv[2:] else 2
pkg='com.midflow.ghostbubblehalloween'
def launch():
    shell('am','force-stop',pkg)
    shell('am','start','-W','-n',pkg+'/com.unity3d.player.UnityPlayerActivity')
    time.sleep(9)
    tap(490,989,1.6)
    return shell('pidof',pkg)
def capture(key):
    (out/f'Resume-{rows}-{key}.png').write_bytes(adb('exec-out','screencap','-p'))
def wait(tag):
    for i in range(54):
        log=adb('logcat','-d','--pid='+pid).decode(errors='replace')
        require('E Unity' not in log,'exception')
        rows=re.findall(r'Unity\s*:\s*((?:GB_|SHOT level=|SCORE_STEP )[^\r\n]*)',log)
        (out/f'Resume-{pid}.txt').write_text('\n'.join(rows)+'\n')
        if tag in log: return log
        time.sleep(.55)
    capture('failure')
    raise ValueError(tag)
pid=launch()
tap(360,827)
wait('GB_BRIEF mode=Survival')
time.sleep(2)
shell('input','swipe',360,830,400,310,360)
wait('SHOT level=1')
log=wait(f'rows={rows} tier=')
ammo=re.search(r'GB_AMMO seq=1 current=(\d+) next=(\d+) cursor=(\d+)',log)
require(ammo,'opening ammo')
expected=re.search(rf'GB_DROP tick=(\d+) rows={rows} .*hash=(\w+)',log)
first=log
capture('saved')
tap(662,61,1.2)
tap(360,600,5)
wait('label=Lưu về trang chủ paused=True' if 'vi=True' in log else 'label=Save & Home paused=True')
pid=launch()
capture('menu')
tap(360,370,1.5)
wait('GB_BRIEF mode=Survival')
time.sleep(1.5)
capture('restored')
shell('input','swipe',360,830,405,310,360)
log=wait('SHOT level=1')
after=re.search(r'GB_AMMO seq=2 current=(\d+) next=(\d+) cursor=(\d+)',log)
require(after and after[1]==ammo[2] and int(after[3])==int(ammo[3])+1,'ammo drift on restore')
actual=re.search(rf'GB_PRESSURE mode=Survival seq=2 tick=(\d+) rows={rows} ',log)
require(actual and int(expected[1])<=int(actual[1])<int(expected[1])+180 and 'before='+expected[2] in log,'checkpoint drift')
events=re.findall(r'Unity\s*:\s*((?:GB_AMMO |SHOT level=)[^\r\n]*)',first+'\n'+log)
verify_ammo('\n'.join(events))
print('GBQA restored sequence, pressure rows, board hash and active timer',expected.groups(),actual[1])

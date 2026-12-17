"""Exercise the home shortcut and locked stages only on an offline, fresh QA emulator."""
from pathlib import Path
import sys
import time

from ModeWins import adb, shell, tap, require


def test(root, guest):
    require(shell('getprop', 'ro.boot.qemu.avd_name') == 'GBQA', 'QA emulator only')
    require(shell('cmd', 'connectivity', 'airplane-mode') == 'enabled', 'offline only')
    pkg = 'com.midflow.ghostbubblehalloween'
    out = root / 'navigation'
    out.mkdir(exist_ok=True)
    shell('am', 'force-stop', pkg)
    shell('wm', 'size', '720x1280')
    shell('am', 'start', '-W', '-n', pkg+'/com.unity3d.player.UnityPlayerActivity')
    pid = shell('pidof', pkg)
    require(pid.isdigit(), 'launch')

    def taps():
        raw = adb('logcat', '-d', '--pid='+pid).decode(errors='replace')
        rows = [line.split('GB_TAP ')[-1] for line in raw.splitlines() if 'GB_TAP ' in line]
        (out/'taps.txt').write_text('\n'.join(rows)+'\n')
        require('E Unity' not in raw and 'FATAL EXCEPTION' not in raw, 'Unity exception')
        return rows

    def capture(name):
        (out/(name+'.png')).write_bytes(adb('exec-out', 'screencap', '-p'))

    for _ in range(45):
        if b'GB_PERF scene=menu ' in adb('logcat', '-d', '--pid='+pid):
            break
        time.sleep(1)
    time.sleep(2)
    capture('home')
    tap(565, 87)
    capture('shop')
    require('label=Shop ' in taps()[-1], 'Shop shortcut')
    if guest:
        tap(235, 865)
        capture('video-offline')
        require('label=Video ' in taps()[-1], 'video request')
        tap(484, 865)
        tap(360, 830)
        capture('banner-offline')
        require('label=Enable samples ' in taps()[-1], 'opt in')
        tap(360, 830)
        require('label=Turn off ' in taps()[-1], 'opt out')
        tap(360, 954)
        tap(238, 971)
        tap(360, 864)
        capture('prices-offline')
        require('label=Check Play prices ' in taps()[-1], 'price request')
        tap(360, 972)
        tap(482, 972)
    else:
        tap(360, 863)
        capture('guide')
        require('label=Ticket guide ' in taps()[-1], 'guide')
        tap(360, 964)
        tap(360, 970)
    tap(490, 989)
    require('label=Modes ' in taps()[-1], 'back to menu')
    for name, x, y in [('Rescue',219,482), ('Precision',501,482), ('Boss',219,595),
                       ('TimeAttack',219,708), ('ClearAll',501,708)]:
        before = taps()
        tap(x, y)
        capture(name)
        opened = taps()
        require(len(opened)==len(before)+1, name)
        tap(257, 480)
        require(taps()==opened, 'locked stage accepted a tap in '+name)
        tap(360, 1008)
        require('label=Back ' in taps()[-1], name+' back')
    print('Home, shop, offline controls and five locked stage selectors verified. Guest:', guest)


if __name__ == '__main__':
    test(Path(sys.argv[1]), '--guest' in sys.argv)

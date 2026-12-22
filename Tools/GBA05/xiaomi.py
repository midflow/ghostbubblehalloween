"""Xiaomi 14T, QA 12 only. Open QA > Rescue 4 with full Flame. Run with adb on PATH and Pillow."""
import hashlib
import argparse, io, json, re, shlex, subprocess, time
from pathlib import Path
from PIL import Image, ImageChops, ImageStat

APP = 'com.midflow.ghostbubble.qa'
ACT = APP+'/com.unity3d.player.UnityPlayerActivity'


def require(ok, msg):
    if not ok:
        raise RuntimeError(msg)


def run(transport, out, capture_resets=False):
    out.mkdir(parents=True, exist_ok=False)
    adb = ['adb', '-t', str(transport)]

    def shell(cmd):
        return subprocess.check_output(adb+['shell',cmd], timeout=9).decode().strip()

    def record(event, **fields):
        with (out/'session.jsonl').open('a') as f:
            print(json.dumps(dict(event=event, **fields)), file=f)

    require(shell('getprop ro.product.device')=='degas', 'device')
    require(shell('wm size')=='Physical size: 1220x2712','resolution')
    require('versionCode=12 ' in shell('dumpsys package '+APP+' | grep versionCode'), 'version')
    pid = shell('pidof '+APP)
    require(pid.isdigit(), 'missing QA')
    guard = ('[ "$(pidof '+APP+')" = '+pid+' ] && dumpsys window | grep mCurrentFocus | grep -Fq '+ACT+' || exit 44; ')
    layer = shell(guard+"dumpsys SurfaceFlinger --list | grep -F 'SurfaceView["+ACT+"](BLAST)'")
    name = re.search(r'([0-9a-f]+ SurfaceView\[.*?\]\(BLAST\)#\d+)',layer)
    require(name and len(layer.splitlines())==1,'surface')
    latency = 'dumpsys SurfaceFlinger --latency '+shlex.quote(name.group(1))
    stamp = "cut -d' ' -f1 /proc/uptime"

    def check(kind, i, attempt=0):
        shell(guard+'true')
        png = subprocess.check_output(adb+['exec-out','screencap','-p'],timeout=8)
        shell(guard+'true')
        im = Image.open(io.BytesIO(png)).convert('RGB')
        require(im.size==(1220,2712),'size')
        # Compare the Flame HUD (board layouts vary), or the defeat heading and Retry button.
        box = (75,176,1140,297) if kind=='ready' else (144,660,1080,1820)
        diff = ImageChops.difference(im.crop(box),refs[kind])
        error = sum(ImageStat.Stat(diff).mean)/3
        if kind=='loss' and error>=18:
            # Variant 1 allows eight shots. Never tap Retry until the loss dialog matches.
            hud=im.crop((75,176,1140,297))
            if sum(ImageStat.Stat(ImageChops.difference(hud,refs['ready'])).mean)/3 < 22:
                return False
        if error>=18 and attempt<2:
            record('transition', cycle=i, at=float(shell(guard+stamp)), error=round(error,2))
            time.sleep(.65)
            return check(kind,i,attempt+1)
        record(kind, cycle=i, error=round(error,2), at=float(shell(guard+stamp)))
        require(error<18, 'unexpected '+kind+' screen')
        if i in (1,10,25,50) or i%20==0:
            (out/(kind+str(i)+'.png')).write_bytes(png)

        return True

    signatures={'retry':'35523d1ef5b51532834453f8348e0a1caa7f20e5b4bdf4eab6b34d02b0fa9d1a',
                'defeat':'67166e4890aa198b66fe375501ed3fedac70fe387b56c36e7b25286e0f29409d'}
    refs={}
    for kind,file,box in [('ready','retry',(75,176,1140,297)),('loss','defeat',(144,660,1080,1820))]:
        ref=(out.parent/(file+'.png')).read_bytes()
        require(hashlib.sha256(ref).hexdigest()==signatures[file], 'QA reference mismatch')
        refs[kind]=Image.open(io.BytesIO(ref)).convert('RGB').crop(box)
    start=float(shell(guard+stamp))
    record('start',at=start,pid=int(pid))
    last_reset=""
    i=0
    check('ready',1)
    while True:
        i+=1
        for shot in range(1,13):
            data=shell(guard+stamp+'; input swipe 610 2000 610 780 310 || exit 45; sleep 1.45; '+latency)
            lines=data.splitlines()
            frames=[int(x.split()[1]) for x in lines[2:] if len(x.split())==3 and 0<int(x.split()[1])<2**62]
            require(frames,'frame data')
            record('shot',at=float(lines[0]),cycle=i,shot=shot,frames=frames)
            if shot>=7:
                time.sleep(.8)
                if check('loss',i):
                    break
        else:
            raise RuntimeError('no validated loss')
        retry=float(shell(guard+stamp+'; input tap 610 1744 || exit 46'))
        time.sleep(1.65)
        lines=shell(guard+latency).splitlines()
        record('retry',cycle=i,at=retry,frames=[int(x.split()[1]) for x in lines[1:] if len(x.split())==3 and 0<int(x.split()[1])<2**62])
        check('ready',i+1)
        if capture_resets:
            # Read only our QA marker, never persist unfiltered logcat.
            line=shell(guard+'logcat -d -v epoch --pid='+pid+
                         " -s Unity | grep 'GB_QA_RETRY ' | tail -1")
            marker = line[line.find('GB_QA_RETRY '):] if line and line!=last_reset else ''
            last_reset=line
            if re.fullmatch(r'GB_QA_RETRY grid=-?\d+ mode=Rescue stage=\d+ sequence=\d+ score=\d+ shots=\d+ flame=\d+ assisted=(True|False)',marker):
                with (out/'resets.txt').open('a') as log:
                    print(marker,file=log)
        mem=shell(guard+'dumpsys meminfo '+APP+" | grep -E 'Heap:|Graphics:|Private Other:|TOTAL PSS:'; dumpsys thermalservice | grep 'Thermal Status:'; dumpsys battery | grep 'temperature:'")
        now=float(shell(guard+stamp))
        record('checkpoint',cycle=i,at=now,metrics=mem)
        print(i,round(now-start,2),mem.split('TOTAL PSS:')[-1].split()[0],flush=True)
        if now-start>=1200 and i>=50:
            record('finish',at=now,cycles=i)
            return
        require(now-start<1650,'time limit')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('transport',type=int)
    parser.add_argument('out',type=Path)
    parser.add_argument('--capture-resets', action='store_true')
    args=parser.parse_args()
    run(args.transport,args.out,args.capture_resets)

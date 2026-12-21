"""Exercise VI Rescue 1 through touch. 720x1280 isolated emulator only."""
from pathlib import Path
import io,re,time,subprocess,sys,os,shlex
from PIL import Image,ImageChops,ImageStat
def adb(*args):
    return subprocess.check_output(['adb',*args],timeout=16)
def sh(*args):return adb('shell',*args).decode().strip()
def snap():return Image.open(io.BytesIO(adb('exec-out','screencap','-p'))).convert('RGB')
def diff(a,b):
    return sum(ImageStat.Stat(ImageChops.difference(a,b)).mean)/3
def tap(x,y):
    guard()
    sh('input','tap',str(x),str(y))
    time.sleep(.85)
pkg='com.midflow.ghostbubble'
if not __debug__: raise RuntimeError("Assertions required")
assert os.environ['ANDROID_SERIAL'].startswith('emulator-') and sh('getprop','ro.kernel.qemu')=='1'
pid=sh('pidof',pkg)
assert pid.isdigit()
def guard():
    if sh('pidof',pkg)!=pid or pkg+'/' not in sh('dumpsys','window','|','grep','mCurrentFocus'):
        raise RuntimeError('PID or foreground changed')
root=Path(sys.argv[1]);root.mkdir()
start=time.monotonic()
initial=snap()
assert initial.size==(720,1280)
initial.save(root/'ready.png')
button=(25,1167,230,1230)
ref=initial.crop(button)
print('cycle,elapsed,pssKiB,graphicsKiB,nativeKiB,javaKiB,shotDiff,resetDiff',flush=True)
cycle=0
while cycle<50 or time.monotonic()-start<1200:
    guard()
    cycle+=1
    for x in (396,310,414):
        guard()
        sh('input','swipe','360','959',str(x),'363','360')
        time.sleep(3.9)
    layer=re.search(r'(SurfaceView\[com\.midflow\.ghostbubble/[^ ]+\(BLAST\)#\d+)',sh('dumpsys','SurfaceFlinger','--list'))
    if layer:
        (root/f'latency{cycle}.txt').write_text(sh('dumpsys','SurfaceFlinger','--latency',shlex.quote(layer[1])))
    fired=snap()
    delta=diff(fired.crop(button),ref)
    if cycle%10==1:fired.save(root/f'fired{cycle}.png')
    if delta<.5:
        fired.save(root/'failure.png');raise RuntimeError('shot count unchanged')
    guard()
    tap(650,131);tap(360,756);tap(360,707)
    time.sleep(2.3)
    ready=snap()
    reset=diff(ready.crop(button),ref)
    if reset>7:
        ready.save(root/'failure.png');raise RuntimeError('failed restart')
    info=sh('dumpsys','meminfo',pkg)
    def val(key):return re.search(key+r':\s+(\d+)',info)[1]
    print(cycle,round(time.monotonic()-start,2),val('TOTAL PSS'),val('Graphics'),val('Native Heap'),val('Java Heap'),round(delta,2),round(reset,2),sep=',',flush=True)
    if cycle%10==1:
        ready.save(root/f'restart{cycle}.png')
        (root/f'frames{cycle}.txt').write_text(sh('dumpsys','gfxinfo',pkg,'framestats'))

import subprocess as sp,re,time,json,shlex
from pathlib import Path
import sys
if len(sys.argv)!=3 or sys.argv[1]!='--exclusive-rescue-4':
    sys.exit('Requires an unlocked dedicated SM-G998B at the start of QA Rescue 4')
d=Path(sys.argv[2])
d.mkdir()

def shell(cmd):
 return sp.check_output(['adb','-d','shell',cmd],timeout=14,text=True).strip()
app='com.midflow.ghostbubble.qa'
pid=shell('pidof '+app)
if not pid.isdigit() or shell('getprop ro.product.model')!='SM-G998B' or not shell('wm size').endswith('1080x2400'):
    sys.exit('Wrong QA device or display')
guard=f'test "$(pidof {app})" = {pid} && dumpsys window |grep mCurrentFocus|grep -Fq "{app}/com.unity3d.player.UnityPlayerActivity" || exit 44; '
surface=re.search(r'SurfaceView\[com.midflow.ghostbubble.qa/[^ ]+?\(BLAST\)#\d+',shell(guard+'dumpsys SurfaceFlinger --list'))[0]
def markers():
 return re.findall('GB_QA_RETRY grid=-?\\d+ mode=Rescue stage=4 sequence=0 score=0 shots=\\d+ flame=\\d+ assisted=False',shell(guard+'logcat -d -b main --pid='+pid+' -s Unity |grep GB_QA_RETRY | tail -1'))
def tap(x,y):
 shell(guard+f'input tap {x} {y}')
 time.sleep(.77)
def sample(k):
 a=shell(guard+'dumpsys SurfaceFlinger --latency '+shlex.quote(surface))
 frames=[int(l.split()[1]) for l in a.splitlines() if len(l.split())==3 and 0<int(l.split()[1])<2**62]
 mem=shell(guard+'dumpsys meminfo '+pid+' |grep "TOTAL PSS"') if k%4==0 else ''
 with (d/'session.jsonl').open('a') as f:print(json.dumps([i,k,time.monotonic()-start,frames,mem]),file=f)
def resets():
 return shell(guard+'logcat -d -b main -v monotonic --pid='+pid+' -s Unity |grep GB_QA_RETRY|tail -1')
start=time.monotonic()
for i in range(1,51):
 before=resets()
 for k in range(4):
  shell(guard+f'input swipe 540 1850 {360+100*k} 800 300')
  time.sleep(1.55)
  sample(k)
 tap(975,145)
 tap(540,1364)
 tap(540,1298)
 time.sleep(1.2)
 sample(4)
 after=resets()
 print(i,after,flush=True)
 if not markers() or before==after:raise RuntimeError('retry unavailable')
 while time.monotonic()-start<i*24.04:
  time.sleep(1)
  sample(5)
print('DONE',time.monotonic()-start)

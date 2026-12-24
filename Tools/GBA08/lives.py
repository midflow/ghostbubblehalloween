"""Inspect only the throwaway emulator's guest save. Never inject a live account."""
import hashlib, json, subprocess, sys, time
from pathlib import Path

app='com.midflow.ghostbubble.qa'
activity=app+'/com.unity3d.player.UnityPlayerActivity'
root='/sdcard/Android/data/'+app+'/files/'
prefix=root+'gb-'+hashlib.sha256(b'guest').hexdigest().upper()
evidence=Path(sys.argv[1])
evidence.mkdir(exist_ok=True)

def adb(*args):
    return subprocess.check_output(['adb','-s','emulator-5586',*args],timeout=30)

def shell(*args):
    return adb('shell',*args).decode().strip()

def require(value,msg):
    if not value:
        raise ValueError(msg)

def read():
    profiles=[]
    for ext in ['.a','.b','.guard']:
        if shell('if test -f '+prefix+ext+'; then echo found; fi')!='found':
            continue
        header,body=adb('exec-out','cat',prefix+ext).split(b'\n',1)
        require(header.decode()==hashlib.sha256(body).hexdigest().upper(),'digest')
        p=json.loads(body)
        require(p['owner']=='guest' and p['schema']==2,'guest only')
        profiles.append(p)
    return max(profiles,key=lambda p:p['revision'])

def launch(key):
    shell('am','force-stop',app)
    shell('am','start','-W','-n',activity)
    time.sleep(6)
    focus()
    shell('input','tap','360','840')
    time.sleep(4)
    focus()
    (evidence/(key+'.png')).write_bytes(adb('exec-out','screencap','-p'))
    p=read()
    print(key,{k:p.get(k) for k in ['lives','lifeDeadline','coins','tickets','gems','boosts','modeOpen','language','revision']},flush=True)
    return p

def focus():
    require(activity in shell('dumpsys window|grep mCurrentFocus'),'foreground')

def now():
    return int(shell('date','+%s'))

require(shell('getprop','ro.kernel.qemu')=='1' and shell('getconf','PAGE_SIZE')=='16384','AVD only')
p=read()
print('before',p['lives'],p['lifeDeadline']-now(),flush=True)
if sys.argv[2]=='wait':
    require(p['lives']==0 and 0<p['lifeDeadline']-now()<=900,'real zero with running timer')
    time.sleep(p['lifeDeadline']-now()+4)
    q=launch('natural')
    require(q['lives']==1 and q['lifeDeadline']==p['lifeDeadline']+900,'natural refill')
    require(launch('one-again')['lives']==1,'duplicate refill')
elif sys.argv[2]=='upgrade':
    # Schema-only fixture. A Play-signed update is a separate gate.
    for name in ['Profile.cs','ProfileStore.cs']:
        f=Path('Assets/SweetHalloween/Scripts/Progression')/name
        require(f.read_bytes()==subprocess.check_output(['git','show','813f8cdf47cc17d8cd268812a2120afb4330ed13:'+str(f)]),name)
    require(not p.get('orders'),'empty test ledger')
    p.update(revision=117,coins=307,gems=13,tickets=2,boosts=[1,2,3],language=1,lives=0,lifeDeadline=0,modeOpen=[7,5,3,4,2])
    p['cleared'][0]=True
    p['stars'][0]=2
    p['scores'][0]=10200
    body=json.dumps(p,separators=(',',':')).encode()
    data=hashlib.sha256(body).hexdigest().upper().encode()+b'\n'+body
    f=evidence/'schema2.fixture'
    f.write_bytes(data)
    shell('am','force-stop',app)
    require(shell('pm','clear',app)=='Success','AVD reset')
    shell('mkdir','-p',root)
    adb('push',str(f),prefix+'.a')
    for key in ['upgrade','upgrade-again']:
        q=launch(key)
        require(q['revision']>117 and q['lifeDeadline']>now(),'new recovery timer')
        for k in ['coins','gems','lives','language','tickets','modeOpen','boosts','scores','stars','cleared']:
            require(q[k]==p[k],k)
else:
    raise ValueError('use wait or upgrade')

"""One persistent, non-reconnecting adb shell for the calibrated Rescue workload."""
import argparse
import datetime
import fcntl
import json
import os
from pathlib import Path
import re
import secrets
import select
import shlex
import subprocess
import tempfile
import time

from PlayIntegration.PssPolicy import GAMEPLAY_MIB, within_budget
from MeasureAndroidPlay import measure, PKG, require, pss_samples
from RescueSoak import ACTIONS, state
from ReviewRescueSoak import check_surface, review


def failure(message):
    if re.search(r'device (offline|disconnected|not found)|no devices/emulators|transport error',message,re.I):
        return 'DEVICE_DISCONNECT'
    if 'daemon not running' in message or 'failed to start daemon' in message:
        return 'ADB_DAEMON_FAILURE'
    return 'TRANSPORT_LOST_UNKNOWN'


class Transport:
    """A lost shell ends the session even if another client brings adb back."""
    def __init__(self):
        self.client = subprocess.Popen([os.environ['ANDROID_HOME']+'/platform-tools/adb',
                                        '-d','shell','-T'], stdin=subprocess.PIPE,
                                       stdout=subprocess.PIPE,stderr=subprocess.STDOUT,bufsize=0)

    def close(self):
        self.client.stdin.close()
        if self.client.poll() is None:
            self.client.terminate()
        try:
            self.client.wait(2)
        except subprocess.TimeoutExpired:
            self.client.kill()
            self.client.wait()
        self.client.stdout.close()

    def __call__(self,*args):
        # Only raw shell command in the sampler is the validated layer query.
        cmd = args[0] if len(args)==1 else ' '.join(map(shlex.quote,args))
        marker = secrets.token_hex(12)
        packet = (cmd+"; printf '\\n"+marker+" %d\\n' $?\n").encode()
        response = bytearray()
        limit = time.monotonic()+6
        try:
            require(self.client.stdin.write(packet)==len(packet),'ADB_SHORT_WRITE')
        except BrokenPipeError:
            raise RuntimeError('ADB_CLIENT_EXIT') from None
        while True:
            ready = select.select([self.client.stdout],[],[],max(0,limit-time.monotonic()))[0]
            require(ready and time.monotonic()<limit,'TOOL_TIMEOUT')
            chunk = os.read(self.client.stdout.fileno(),65536)
            if not chunk:
                code = self.client.poll()
                if code is not None and code<0:
                    raise RuntimeError('HOST_CLIENT_SIGNAL_'+str(-code))
                raise RuntimeError(failure(response.decode(errors='replace')))
            response.extend(chunk)
            require(len(response)<16*1024*1024,'TOOL_OUTPUT_LIMIT')
            if response.endswith(b'\n') and marker.encode() in response[-48:]:
                data, rc = response.rsplit(marker.encode(),1)
                require(rc.strip().isdigit(),'TOOL_FRAMING')
                require(int(rc)==0,'DEVICE_COMMAND_EXIT_'+rc.strip().decode())
                return data.decode(errors='replace').strip()


def incident(log,pid):
    if re.search(r'\bam_anr\s*:\s*\[\d+,'+pid+','+re.escape(PKG)+r'[,\]]',log):
        return 'APP_ANR'
    if re.search(r'\bam_crash\s*:\s*\[\d+,'+pid+','+re.escape(PKG)+r'[,\]]',log):
        return 'APP_CRASH'
    if 'OutOfMemoryError' in log:
        return 'APP_OOM'
    if 'FATAL EXCEPTION' in log or 'Fatal signal ' in log:
        return 'APP_CRASH'
    if re.search(r'\bE Unity\s*:',log):
        return 'UNITY_ERROR'


class Controller:
    def __init__(self,out,transport,width):
        self.out,self.transport,self.width = out,transport,width
        self.pid = None
        self.cursor = None
        self.step = self.cycles = 0
        self.next_action = 0
        self.next_guard = 0
        self.aims = None
        self.origin = time.monotonic()

    def log(self,kind,**fields):
        with (self.out/'controller.jsonl').open('a') as stream:
            print(json.dumps(dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
                                  elapsed=round(time.monotonic()-self.origin,4),kind=kind,
                                  pid=self.pid,**fields)),file=stream)

    def command(self,*args):
        now = time.monotonic()
        label = 'frames' if len(args)==1 else args[0]
        try:
            return self.transport(*args)
        finally:
            self.log('command',name=label,ms=round(1000*(time.monotonic()-now),2))

    def incidents(self):
        # ActivityManager events originate in system_server. Filter in memory,
        # never persist other package names or historical crashes.
        log = self.command('logcat','-b','events','-v','epoch','-d','-s',
                           'am_anr:I','am_crash:I','am_kill:I','am_pause_activity:I',
                           'am_resume_activity:I','am_on_paused_called:I')
        current=set(log.splitlines())
        new=current-self.cursor if self.cursor is not None else set()
        self.cursor=current
        for line in new:
            if PKG not in line:
                continue
            issue=incident(line,self.pid)
            if issue:
                raise RuntimeError(issue)
            if 'am_kill' in line and ','+self.pid+','+PKG+',' in line:
                raise RuntimeError('SYSTEM_KILL')
            if 'am_pause_activity' in line or 'am_on_paused_called' in line:
                raise RuntimeError('ACTIVITY_PAUSED')
            if 'am_resume_activity' in line:
                self.log('activity_resumed')

    def guard(self):
        self.incidents()
        live = self.command('pidof',PKG)
        require(live==self.pid,'PID_CHANGED')
        focused = self.command('dumpsys','window')
        require(any('mCurrentFocus' in l and PKG+'/com.unity3d.player.UnityPlayerActivity' in l
                    for l in focused.splitlines()),'FOCUS_LOST')
        self.log('focused')
        self.next_guard=time.monotonic()+1

    def read(self):
        log = self.command('logcat','-d','-t','500','--pid='+self.pid,
                           '-s','Unity:I','AndroidRuntime:E','libc:F')
        issue = incident(log,self.pid)
        if issue:
            raise RuntimeError(issue)
        rows = re.findall(r'Unity\s*:\s*((?:SHOT |GB_(?:PERF|CENSUS|TAP|BRIEF|LAUNCH|END) )[^\r\n]*)',log)
        self.log('tail',events=[x for x in rows[-10:] if not x.startswith('GB_TAP ')])
        return rows

    def inspect(self):
        rows = self.read()
        events = [x for x in rows if not x.startswith(('GB_PERF ','GB_CENSUS '))]
        shots = [x for x in events[next((i for i in reversed(range(len(events)))
                                        if events[i].startswith('GB_BRIEF ')),0):] if x.startswith('SHOT ')]
        aims = [re.search(r' aim=(\S+) ',x)[1] for x in shots if ' aim=' in x]
        require(len(aims)==len(shots),'AIM_UNAVAILABLE')
        if self.aims is not None:
            require(aims==self.aims[:len(aims)],'INPUT_DIVERGENCE')
        result = state(events)
        if self.aims is None:
            require(result==3,'initial three-shot probe required')
            check_surface(rows,self.width)
            self.aims=aims
        return result

    def preflight(self):
        self.command('echo','ready')
        require(self.command('wm','size')=='Physical size: 1220x2712','unexpected screen')
        self.pid = self.command('pidof',PKG)
        require(self.pid.isdigit(),'single process required')
        self.guard()
        self.inspect()
        self.vitals(0)

    def vitals(self,second):
        thermal = re.search(r'Thermal Status:\s*(\d+)',self.command('dumpsys','thermalservice'))
        mem = re.search(r'MemAvailable:\s*(\d+)',self.command('cat','/proc/meminfo'))
        require(thermal and mem,'missing device health')
        self.log('health',second=second,thermal=int(thermal[1]),available_kib=int(mem[1]),
                 host_load=os.getloadavg(),host_free_bytes=self.host_free())

    @staticmethod
    def host_free():
        # Optional host diagnostic. Never save raw process lists or environment.
        try:
            return os.sysconf('SC_AVPHYS_PAGES')*os.sysconf('SC_PAGE_SIZE')
        except (ValueError,OSError):
            try:
                raw=subprocess.check_output(['/usr/bin/vm_stat'],timeout=.5,text=True)
                return int(re.search(r'page size of (\d+)',raw)[1])*int(re.search(r'Pages free:\s*(\d+)',raw)[1])
            except (TypeError, OSError, subprocess.SubprocessError):
                return None

    def tick(self,start,completed):
        elapsed=time.monotonic()-start
        require(elapsed<1230,'CAPTURE_TIMEOUT')
        # Leave the game on a resolved board instead of opening Pause at the deadline.
        if elapsed<4 or time.monotonic()<self.next_action or (self.step==0 and elapsed>=1175):
            if time.monotonic()>=self.next_guard:
                self.guard()
            return
        expected,action,delay = ACTIONS[self.step]
        self.guard()
        observed = self.inspect()
        self.guard()
        require(observed==expected,'unexpected gesture state')
        if self.step==0 and self.next_action:
            self.cycles+=1
            self.log('verified_restart',cycle=self.cycles)
        # A single intent is durable before dispatch. No retry after uncertain delivery.
        self.log('send_once',step=self.step,gesture=action,minute=completed+1)
        self.command('input',*map(str,action))
        self.step=(self.step+1)%len(ACTIONS)
        self.next_action=time.monotonic()+delay

    def finish(self,start,times):
        self.guard()
        observed=self.inspect()
        require(observed==ACTIONS[self.step][0],'last action incomplete')
        if self.step==0 and observed==3:
            self.cycles+=1
        seconds=(times[-1]-times[0])/1e9
        require(abs(time.monotonic()-start-seconds)<3,'display clock drift')
        require(self.cycles>=50,'insufficient completed driver cycles')
        ms=sorted((b-a)/1e6 for a,b in zip(times,times[1:]))
        self.log('complete',cycles=self.cycles,p99_ms=ms[int(.99*(len(ms)-1))],seconds=seconds)


def run(out,width):
    out.mkdir()
    ctl=Controller(out,None,width)
    ctl.log('preflight')
    lock=Path(tempfile.gettempdir())/'ghost-bubble-usb.lock'
    try:
        with lock.open('a') as stream:
            fcntl.flock(stream,fcntl.LOCK_EX|fcntl.LOCK_NB)
            transport=Transport()
            try:
                ctl.transport=transport
                ctl.preflight()
                try:
                    measure(out,False,20,controller=ctl)
                except RuntimeError as err:
                    # Preserve the triggering error. Only query the still-open
                    # channel for process/focus failures, never on I/O failure.
                    if str(err) in ('PID_CHANGED','DEVICE_COMMAND_EXIT_1','FOCUS_LOST','game not foreground','process changed'):
                        try:
                            ctl.incidents()
                            ctl.read()
                        except RuntimeError as diagnostic:
                            ctl.log('diagnostic',reason=str(diagnostic))
                    raise
                pss,fps=review(out,width,True)
                peak=max(pss_samples(out))
            finally:
                transport.close()
    except BaseException as exc:
        ctl.log('aborted',reason=str(exc) if isinstance(exc,RuntimeError) else type(exc).__name__)
        raise
    ctl.log('capture_verified',median_pss_mib=pss,peak_pss_mib=peak/1024,average_fps=fps,
            memory_limit_mib=GAMEPLAY_MIB,memory_target=within_budget(peak),frame_target=fps>=59)
    require(within_budget(peak) and fps>=59,'PERFORMANCE_TARGET_MISSED')


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('out',type=Path)
    parser.add_argument('width',type=int,choices=(720,900,1220))
    args=parser.parse_args()
    run(args.out,args.width)

"""Offline only. No USB, emulator, real app, or wall-clock delay."""
import contextlib
import io
import json
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

import EnduranceController as ec
from RescueSoak import ACTIONS, BRIEF, CELLS, HASHES


class Phone:
    def __init__(self):
        self.now=0
        self.rows=[]
        self.calls=[]
        self.reset=0
        self.focus=True
        self.pid='123'
        self.event_log=''
        self.board()
        for i in range(3):
            self.shot(i)

    def wait(self,seconds):
        self.now+=seconds

    def emit(self,line):
        self.rows.append(f'{len(self.rows)} I Unity: '+line)

    def board(self):
        self.emit('GB_LAUNCH seed=1729 origin=613.993,2140.864')
        self.emit(BRIEF)
        self.emit('GB_PERF scene=game render=1220x2712 allocated=41 reserved=42 managed=10 texture=1')
        self.emit(f'GB_CENSUS restart={self.reset} edges=2 walls=2 particles=5')

    def shot(self,i):
        self.emit(f'SHOT level=62 seed=1729 seq={i+1} aim={i},4 cell={CELLS[i]} after={HASHES[i]} result=Ready cast=None')

    def close(self):
        self.closed=True

    def __call__(self,*cmd):
        self.now+=.005
        if cmd[0]=='input':
            step=len(self.calls)%6
            self.calls.append(cmd)
            if cmd[1:]!=tuple(map(str,ACTIONS[step][1])):
                raise AssertionError('unexpected input')
            if step==0:
                self.emit('GB_TAP scene=game label=Pause paused=False')
            elif step<=2:
                self.emit('GB_TAP scene=game label=Restart paused=True')
                if step==2:
                    self.reset+=1
                    self.board()
            else:
                self.shot(step-3)
            return ''
        if cmd[0]=='echo': return 'ready'
        if cmd[0]=='pidof': return self.pid
        if cmd[0]=='wm': return 'Physical size: 1220x2712'
        if cmd[0]=='cat': return 'MemAvailable: 234567 kB'
        if cmd[0]=='logcat':
            if 'events' in cmd: return self.event_log
            return '\n'.join(self.rows[-40:])
        if cmd[0].startswith('dumpsys SurfaceFlinger'):
            n=round(self.now*60)+1
            return 'period\n'+'\n'.join(f'0 {i*1000000000//60} 0' for i in range(max(1,n-126),n+1))
        activity=ec.PKG+'/com.unity3d.player.UnityPlayerActivity' if self.focus else 'other/private'
        if cmd[1]=='window': return 'mCurrentFocus=Window{'+activity+'}'
        if cmd[1]=='activity': return 'topResumedActivity='+activity
        if cmd[1]=='thermalservice': return 'Thermal Status: 0'
        if cmd[1]=='SurfaceFlinger': return '{abc SurfaceView['+activity+'](BLAST)#1'
        if cmd[1]=='meminfo':
            return ('TOTAL PSS: 330000 TOTAL RSS: 450000 TOTAL SWAP PSS: 10\n'
                    'Graphics: 82000\nPrivate Other: 103000\nCode: 50000\nNative Heap: 40000\nJava Heap: 12000')
        raise AssertionError(cmd)


class Tests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name)
        self.device=Phone()
        self.ctl=ec.Controller(self.root,self.device,1220)
        self.ctl.pid='123'

    def test_one_transport_twenty_simulated_minutes(self):
        out=self.root/'sim'
        fake=self.device
        capture=io.StringIO()
        with patch.object(ec,'Transport',return_value=fake) as open_shell, \
             patch.object(ec.time,'monotonic',lambda:fake.now), patch.object(ec.time,'sleep',fake.wait), \
             patch.object(ec.Controller,'host_free',return_value=None),contextlib.redirect_stdout(capture):
            with self.assertRaisesRegex(RuntimeError,'PERFORMANCE_TARGET_MISSED'):
                ec.run(out,1220)
        open_shell.assert_called_once()
        self.assertTrue(fake.closed)
        self.assertGreaterEqual(len(fake.calls),300)
        self.assertIn('active=20/20',capture.getvalue())
        self.assertIn('PSS samples >300 MiB: 80',capture.getvalue())
        self.assertIn('PSS samples >=250 MiB: 80',capture.getvalue())
        records=[json.loads(x) for x in (out/'controller.jsonl').read_text().splitlines()]
        self.assertEqual(records[-1]['kind'],'capture_verified')
        self.assertFalse(records[-1]['memory_target'])
        self.assertTrue(records[-1]['frame_target'])
        self.assertIn('TOTAL RSS MiB',capture.getvalue())
        self.assertIn('Java Heap MiB',capture.getvalue())
        self.assertTrue(any('p99_ms' in r for r in records))
        self.assertEqual(len(fake.calls),sum(r['kind']=='send_once' for r in records))
        print('SIMULATION ONLY',len(fake.calls),'gestures,',fake.reset,'restarts. 80/80 synthetic PSS failures retained')

    def test_no_reconnect_or_input_retry_on_transport_loss(self):
        out=self.root/'lost'
        def lost(*cmd):
            value=self.device(*cmd)
            if cmd[0]=='input':
                raise RuntimeError('DEVICE_DISCONNECT')
            return value
        fake=self.device
        with patch.object(ec,'Transport') as factory,patch.object(ec.time,'monotonic',lambda:fake.now), \
             patch.object(ec.time,'sleep',fake.wait),patch.object(ec.Controller,'host_free',return_value=None):
            factory.return_value.side_effect=lost
            with self.assertRaisesRegex(RuntimeError,'DEVICE_DISCONNECT'):
                ec.run(out,1220)
            factory.assert_called_once()
            with self.assertRaises(FileExistsError):
                ec.run(out,1220)
        self.assertEqual(len(fake.calls),1)
        journal=(out/'controller.jsonl').read_text()
        self.assertIn('aborted',journal)
        self.assertNotIn('capture_verified',journal)
        self.assertTrue((out/'before.txt').is_file())

    def test_process_focus_and_lifecycle(self):
        self.ctl.guard()
        self.device.focus=False
        with self.assertRaisesRegex(RuntimeError,'FOCUS_LOST'):
            self.ctl.guard()
        self.assertNotIn('other/private',(self.root/'controller.jsonl').read_text())
        self.device.focus=True
        self.device.pid='77'
        with self.assertRaisesRegex(RuntimeError,'PID_CHANGED'):
            self.ctl.guard()
        self.device.event_log='am_pause_activity: [0,1,'+ec.PKG+'/Activity]'
        with self.assertRaisesRegex(RuntimeError,'ACTIVITY_PAUSED'):
            self.ctl.guard()
        self.assertFalse(self.device.calls)

    def test_input_mismatch_even_when_cell_matches(self):
        self.ctl.inspect()
        self.device.rows[-2]=self.device.rows[-2].replace('aim=1,4','aim=-4.54593,-1.60047')
        with self.assertRaisesRegex(RuntimeError,'INPUT_DIVERGENCE'):
            self.ctl.inspect()
        self.assertIn('-4.54593',(self.root/'controller.jsonl').read_text())

    def test_incident_classification(self):
        self.assertEqual(ec.failure('adb: device offline'),'DEVICE_DISCONNECT')
        self.assertEqual(ec.failure('unknown'),'TRANSPORT_LOST_UNKNOWN')
        self.assertEqual(ec.failure('daemon not running'),'ADB_DAEMON_FAILURE')
        self.assertIsNone(ec.incident('am_anr: [0,124,'+ec.PKG+',x]','123'))
        for tag,expected in [('am_anr','APP_ANR'),('am_crash','APP_CRASH')]:
            self.assertEqual(ec.incident(tag+': [0,123,'+ec.PKG+',x]','123'),expected)
        self.assertEqual(ec.incident('OutOfMemoryError','123'),'APP_OOM')

    def test_local_framing_and_failure(self):
        # POSIX shell only. No adb executable is started.
        transport=object.__new__(ec.Transport)
        transport.client=subprocess.Popen(['/bin/sh'],stdin=subprocess.PIPE,stdout=subprocess.PIPE,
                                          stderr=subprocess.STDOUT,bufsize=0)
        self.addCleanup(transport.close)
        self.assertEqual(transport('printf','%s','hello; ignored'),'hello; ignored')
        self.assertEqual(transport('printf','%s','A'*10000),'A'*10000)
        with self.assertRaisesRegex(RuntimeError,'DEVICE_COMMAND_EXIT_1'):
            transport('false')
        with patch.object(ec.select,'select',return_value=([],[],[])):
            with self.assertRaisesRegex(RuntimeError,'TOOL_TIMEOUT'):
                transport('true')

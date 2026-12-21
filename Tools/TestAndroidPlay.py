import unittest
from unittest.mock import patch
from pathlib import Path
import tempfile
import MeasureAndroidPlay as probe
import MemoryBudget
import RescueSoak as soak
import ReviewRescueSoak as review
import CompareAndroidRender as render
import contextlib
import io
from MeasureAndroidPlay import rescue_selected,summarize,window

class AndroidPlay(unittest.TestCase):
    def test_memory_budget_preserves_reported_pss(self):
        raw = 'Graphics: 82000  82000\nCode: 50000  71000\nTOTAL PSS: 256000 TOTAL RSS: 410000 TOTAL SWAP PSS: 64000'
        self.assertEqual(MemoryBudget.counters(raw), [256000, 82000, 50000, 64000])
        for bad in [raw + '\nCode: 50000', raw.replace('Graphics:', 'Other:'),
                    raw.replace('256000', '1000')]:
            with self.assertRaises(RuntimeError):
                MemoryBudget.counters(bad)

    def test_interrupted_capture(self):
        with patch.object(probe, 'shell', return_value='topResumedActivity=other/private') as command:
            probe.require_overlap(10, [10, 11])
            command.assert_not_called()
            with self.assertRaisesRegex(RuntimeError, '^game not foreground$'):
                probe.require_overlap(10, [])
            command.return_value='topResumedActivity='+probe.PKG+'/UnityPlayerActivity'
            with self.assertRaisesRegex(RuntimeError, '^frame ring gap while game foreground$'):
                probe.require_overlap(10, [11])

    def test_lost_focus_after_last_swipe(self):
        def adb(*args):
            return '123' if args[0]=='pidof' else ''
        with patch.object(soak, 'shell', side_effect=adb) as command, \
                patch.object(soak.time, 'sleep'), \
                patch.object(soak, 'state', side_effect=[3,4,5,0,1,2,2]), \
                patch.object(soak, 'foreground', side_effect=[None]*6+[RuntimeError('game not foreground')]):
            with self.assertRaisesRegex(RuntimeError, '^game not foreground$'):
                soak.cycle('123',float('inf'))
            self.assertEqual(6, sum(c.args[0]=='input' for c in command.call_args_list))

    def test_restart_evidence(self):
        rows = [f'GB_CENSUS restart={i} edges=2 walls=2 particles=2' for i in range(1,51)]
        with self.assertRaises(RuntimeError):
            review.check_census(rows[:-1]+[rows[-1].replace('particles=2','particles=155')])
        review.check_census(rows)
        zero = rows[0].replace('restart=1 ', 'restart=0 ')
        review.check_census([zero]+rows)
        for bad in ([zero]+rows[:-1], [zero]+rows[1:], [zero,zero]+rows,
                    rows+[zero], [zero]+rows[1:2]+rows[:1]+rows[2:],
                    [zero.replace('particles=2','particles=155')]+rows):
            with self.assertRaises(RuntimeError):
                review.check_census(bad)
        for bad in [rows[:-1], rows[1:], rows[:3]+rows[4:], rows+[rows[0].replace('edges=2','edges=4')]]:
            with self.assertRaises(RuntimeError):
                review.check_census(bad)

    def test_sequence(self):
        self.assertIn('fps=50.00',summarize([0,20000000,40000000]))
        for times in ([0,1],[0,1,1],[0,3,2]):
            with self.assertRaises(RuntimeError):
                summarize(times)

    def test_rescue_guard(self):
        turns=['GB_LAUNCH seed=1729 origin=613.993,2140.864',soak.BRIEF]
        for i,(cell,digest) in enumerate([(39,'B36D2198'),(37,'BA0516AC'),(28,'CDBA9D4A')]):
            self.assertEqual(soak.state(turns),i)
            turns.append(f'SHOT level=62 seed=1729 seq={i+1} cell={cell} after={digest} result=Ready cast=None')
        self.assertEqual(soak.state(turns),3)
        pause='GB_TAP scene=game label=Pause paused=False'
        restart='GB_TAP scene=game label=Restart paused=True'
        self.assertEqual(soak.state(turns+[pause,restart]),5)
        for invalid in [turns+[restart],turns+['GB_END mode=Rescue'],turns+[pause,pause],
                        turns[:-1]+[turns[-1].replace('28','27')],turns[1:],
                        [turns[0].replace('1729','42')]+turns[1:], turns+[pause,restart,restart,restart]]:
            with self.assertRaises(RuntimeError):
                soak.state(invalid)

    def test_unity_memory_trend(self):
        row = 'GB_PERF scene=game render=720x1601 allocated={} reserved=4194304 managed=100 texture=33'
        output = io.StringIO()
        with contextlib.redirect_stdout(output):
            review.unity_memory(['GB_PERF scene=menu', row.format(1048576), row.format(2097152),
                                 'SHOT level=62', row.format(1572864)])
        self.assertIn('first=1.00 last=1.50 delta=+0.50 increases=1/2', output.getvalue())
        self.assertIn('Unity reserved MiB samples=3 first=4.00 last=4.00', output.getvalue())
        with self.assertRaises(RuntimeError):
            review.unity_memory([row.format('unknown')])

    def test_continuous_capture(self):
        with tempfile.TemporaryDirectory() as root:
            folder=Path(root)
            timestamps=[i*1_000_000_000//60 for i in range(72001)]
            (folder/'frames-ns.txt').write_text(''.join(f'{n}\n' for n in timestamps))
            minute=window(timestamps[:3601])
            records=[]
            events=[]
            for i in range(1,21):
                records.append(f'minute={i} shots=3 '+minute)
                events.append(f'{i} '+soak.BRIEF)
                for j in range(3):
                    events.append(f'{i} SHOT level=62 seed=1729 seq={j+1} cell={soak.CELLS[j]} '
                                  f'after={soak.HASHES[j]} result=Ready cast=None')
            for i in range(15,1201,15):
                (folder/f'pss-{i:04d}.txt').write_text('TOTAL PSS: 260000 TOTAL RSS: 420000 TOTAL SWAP PSS: 1\nJava Heap: 11000\n'
                    'Graphics: 5000\nPrivate Other: 12000\nCode: 5000\nNative Heap: 20000')
            (folder/'timeline.txt').write_text('\n'.join(events))
            (folder/'windows.txt').write_text('\n'.join(records))
            output=io.StringIO()
            with contextlib.redirect_stdout(output):
                review.review(folder)
            self.assertIn('PSS samples >300 MiB: 0',output.getvalue())
            self.assertIn('PSS samples >=250 MiB: 80',output.getvalue())
            for invalid in [records[:2],records[::-1],[records[0].replace('shots=3','shots=4')]+records[1:]]:
                (folder/'windows.txt').write_text('\n'.join(invalid))
                with self.assertRaises(RuntimeError):
                    review.review(folder)

    def test_render_comparison(self):
        with tempfile.TemporaryDirectory() as root:
            folder=Path(root)
            for label,h in [('native',2712),('900',2001),('720',1601)]:
                run=folder/label
                run.mkdir()
                w='1220' if label=='native' else label
                rows=[f'GB_PERF scene=game render={w}x{h} allocated=42',soak.BRIEF]
                for i in range(3):
                    rows.append(f'SHOT level=62 seed=1729 seq={i+1} aim=0.1,4 cell={soak.CELLS[i]} '
                                f'after={soak.HASHES[i]} result=Ready cast=None')
                (run/'events.txt').write_text('\n'.join(rows))
                (run/'frames-ns.txt').write_text(''.join(f'{i*1000000000//60}\n' for i in range(841)))
                for name in ['loaded','played']:
                    (run/(name+'.txt')).write_text('\n'.join(f'{key}: 1024' for key in render.FIELDS))
            with contextlib.redirect_stdout(io.StringIO()):
                render.compare(folder)
                for old,new in [('720x1601','1220x2712'),('720x1601','720x1280'),
                                ('seq=3','seq=1'),('cast=None','cast=Rocket')]:
                    (run/'events.txt').write_text('\n'.join(rows).replace(old,new))
                    with self.assertRaises(RuntimeError):
                        render.compare(folder)

    def test_minute(self):
        minute=[i*1_000_000_000//60 for i in range(3601)]
        self.assertIn('fps=60.00',window(minute))
        with self.assertRaises(RuntimeError):
            window(minute[:-1])

    def test_observation(self):
        def shell(*args):
            if args[0]=='pidof': return '21'
            if args[:2]==('dumpsys','meminfo'): return 'TOTAL PSS: 256000'
            if args[0]=='logcat':
                return '1 I Unity: SHOT level=62' if now[0]>10 and playing else ''
            if args[-1]=='--list':
                return '{abc SurfaceView['+probe.PKG+'/com.unity3d.player.UnityPlayerActivity](BLAST)#1'
            if args[0].startswith('dumpsys SurfaceFlinger'):
                n=round(now[0]*60)+1
                return 'period\n'+'\n'.join(f'0 {i*1000000000//60} 0' for i in range(max(1,n-126),n+1))
            raise AssertionError(args)
        def wait(seconds):
            now[0]+=seconds
        for playing in (True,False):
            now=[0.]
            with tempfile.TemporaryDirectory() as root, patch.object(probe,'shell',shell), \
                    patch.object(probe,'foreground'), patch.object(probe.time,'sleep',wait), \
                    patch.object(probe.time,'monotonic',lambda:now[0]):
                folder=Path(root)/'test'
                if playing:
                    probe.measure(folder,False,1)
                else:
                    with self.assertRaisesRegex(RuntimeError,'inactive minutes'):
                        probe.measure(folder,False,1)
                self.assertIn('at_or_above_250=',probe.pss_report(folder))
                self.assertNotIn('at_or_above_250=0',probe.pss_report(folder))

    def test_screen(self):
        menu='GB_TAP scene=menu label=Ghost Rescue • 17/30 paused=False'
        self.assertTrue(rescue_selected(menu))
        self.assertTrue(rescue_selected(menu.replace('Ghost Rescue','Cứu ma')))
        for invalid in (menu.replace('17','117'),menu.replace('17','18'),menu+'\nGB_BRIEF mode=Rescue',
                        menu+'\nGB_TAP scene=menu label=Back'):
            self.assertFalse(rescue_selected(invalid))

if __name__=='__main__':
    unittest.main()

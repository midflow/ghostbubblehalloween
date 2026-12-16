import unittest
from unittest.mock import patch
from pathlib import Path
import tempfile
import MeasureAndroidPlay as probe
from MeasureAndroidPlay import rescue_selected,summarize,window

class AndroidPlay(unittest.TestCase):
    def test_sequence(self):
        self.assertIn('fps=50.00',summarize([0,20000000,40000000]))
        for times in ([0,1],[0,1,1],[0,3,2]):
            with self.assertRaises(RuntimeError):
                summarize(times)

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

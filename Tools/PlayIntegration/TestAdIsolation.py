import unittest
from AdIsolation import PKG, renderers
from ReviewAdIsolation import timeline, validate_events


class Isolation(unittest.TestCase):
    def test_service_owner_and_deduplication(self):
        def record(pkg,pid):
            return ('* ServiceRecord{abc u0 ' + pkg + '/org.chromium.content.app.SandboxedProcessService0:0}\n'
                    ' app=ProcessRecord{abc ' + str(pid) + ':com.google.android.webview:sandboxed_process0:0/u0i1}\n')
        self.assertEqual(['32'], renderers(record(PKG,32)*2 + record(PKG+'.other',47)))

    def test_same_windows(self):
        a,b = [list(timeline(x,5)) for x in ('control','banner')]
        self.assertEqual(37,len(a))
        self.assertEqual([r[1:] for r in a],[r[1:] for r in b])
        self.assertEqual([0,30,60,120],[t for p,n,t in a if p=='off' and n==10])

    def test_early_init_and_unpaired_release(self):
        def check(events):
            validate_events(''.join('I GB_SAMPLE: '+e+'\n' for e in events),'banner',6)
        boot = ['consent permitted','sdk start','sdk ready']
        cycle = ['banner requested','banner loaded','banner released']
        check(boot+cycle*10)
        with self.assertRaises(RuntimeError):
            check(boot+cycle*9+cycle[:-1])
        with self.assertRaises(RuntimeError):
            check([boot[1],boot[0],boot[2]]+cycle*10)
        with self.assertRaises(ValueError):
            check(boot+cycle*9+['banner requested','banner released','banner loaded'])

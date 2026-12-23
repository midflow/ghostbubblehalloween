import unittest
from observe import sample
from report import summarize


class ProbeChecks(unittest.TestCase):
    def test_phase_alignment(self):
        rows=[dict.fromkeys(('TOTAL PSS','Graphics','GL','EGL','Native Heap','Java Heap',
                             'Private Other','TOTAL RSS'),1024) for _ in range(45)]
        for i,r in enumerate(rows):
            r['ms']=i*1000
        events=list(zip((2000,3000,4000,10000,14000),['video '+s for s in
                    ('requested','loaded','shown','earned','dismissed')]))
        rows[10].update({'TOTAL PSS':350*1024+1,'Graphics':234*1024})
        result=summarize(rows,events)
        self.assertNotIn('over_350_count',result)
        self.assertEqual(result['post30_minus_first_mib'],0)
        self.assertEqual(result['max_after_earned']['Graphics'],234)
        self.assertEqual(result['max_before_earned']['Graphics'],1)
        for bad,ev in [(rows[:-1],events),(rows[3:],events),(rows[:7]+rows[10:],events),
                       (rows,events+events),(rows,events[:-1])]:
            with self.assertRaises(ValueError):
                summarize(bad,ev)

    def test_gl_and_egl_are_separate(self):
        raw="""TOTAL PSS: 410 TOTAL RSS: 880 TOTAL SWAP PSS: 35
Graphics: 64
Java Heap: 30
Native Heap: 35
Private Other: 41
EGL mtrack 4 0
GL mtrack 60 0"""
        self.assertEqual(sample(raw),[410,64,30,35,41,880,35,4,60])
        with self.assertRaises(ValueError):
            sample(raw+'\nGL mtrack 12')

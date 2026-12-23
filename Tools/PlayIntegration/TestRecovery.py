import unittest
from AdRecovery import EVENT, PACKAGE, review, sample


class Recovery(unittest.TestCase):
    def setUp(self):
        self.events = [(n*1000, 'video '+e) for n,e in enumerate(
            ('requested','loaded','shown','earned','dismissed'), 4)]
        self.rows = [(i*1000, 1024*(600 if i==7 else 300 if i>7 else 250), 1024*i)
                     for i in range(69)]

    def test_peak_and_recovery(self):
        result=review(self.rows,self.events,'video')
        self.assertEqual(result['graphics_at_peak'],7)
        self.assertEqual(result['peak'],600)
        self.assertNotIn('ads_limit_mib',result)
        self.assertNotIn('samples_over_limit',result)
        self.assertEqual(result['peak_to_tail'],300)
        self.assertEqual(result['tail_minus_base'],50)
        self.assertEqual(result['post_60'],300)
        self.assertEqual(result['delta_60'],50)
        self.assertEqual(result['video_earned'],600)

    def test_recovery_spike_between_milestones(self):
        rows = list(self.rows)
        rows[7] = (7000, 350*1024, 100)
        rows[20] = (20000, 350*1024+1, 100)
        result = review(rows,self.events,'video')
        self.assertEqual(result['peak'],350)
        self.assertEqual(result['peak_through_recovery'],350+1/1024)
        self.assertEqual(result['tail_median'],300)

    def test_tail_detects_retention_without_a_high_peak(self):
        held=[(ms,310*1024 if ms>=50000 else 250*1024,gl) for ms,pss,gl in self.rows]
        result=review(held,self.events,'video')
        self.assertEqual(result['tail_minus_base'],60)
        self.assertEqual(result['peak_to_tail'],-60)
        with self.assertRaises(ValueError):
            review(held[:-2]+[(67000,-1,0),held[-1]],self.events,'video')

    def test_missing_or_duplicate(self):
        for bad in [self.events[:-2]+self.events[-1:],self.events+self.events[-1:],
                    self.events[:-1], self.events[::-1]]:
            with self.assertRaises(ValueError):
                review(self.rows,bad,'video')
        for bad in [self.rows[:-1], self.rows[3:], self.rows[:30]+self.rows[33:]]:
            with self.assertRaises(ValueError):
                review(bad,self.events,'video')

    def test_filtered_fields(self):
        self.assertTrue(EVENT.fullmatch('12345.234  123 123 I GB_SAMPLE: video earned'))
        self.assertFalse(EVENT.fullmatch('12345.234  123 123 I GB_SAMPLE: video user=12'))
        raw="""Java Heap: 10
Native Heap: 11
Code: 12
Graphics: 13
Private Other: 14
TOTAL PSS: 55 TOTAL RSS: 100 TOTAL SWAP PSS: 4"""
        focus=PACKAGE+'/AdActivity'
        data=sample(raw,10,'', 'SurfaceView '+focus, focus)
        self.assertEqual(data,[10,55,13,10,11,12,14,4,100,'','','',1,1,'ad',''])
        alt=sample(raw.replace('TOTAL SWAP PSS','TOTAL SWAP (KB)'),10,'','',focus)
        self.assertEqual((alt[7],alt[-1]),('',4))
        with self.assertRaises(ValueError):
            sample(raw.split('TOTAL SWAP')[0],10,'','',focus)
        with self.assertRaises(ValueError):
            sample(raw,10,'','','other')

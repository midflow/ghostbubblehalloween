import unittest
from pathlib import Path
from tempfile import TemporaryDirectory

from CheckGuestSession import check_lifecycle, review_trace
from MeasureGuestMemory import read_memory


class GuestMemory(unittest.TestCase):
    def test_pss_not_rss_or_swap(self):
        raw = """Java Heap: 1 100
        Native Heap: 2 200
        Code: 3 300
        Graphics: 4 400
        Private Other: 5
        TOTAL PSS: 24 TOTAL RSS: 1000 TOTAL SWAP PSS: 9"""
        self.assertEqual(read_memory(raw), [24, 4, 1, 2, 3, 5, 9])
        for bad in [raw*2, raw.replace('Graphics:', 'Unknown:')]:
            with self.assertRaises(ValueError):
                read_memory(bad)

    def test_peak_includes_graphics_from_same_sample(self):
        with TemporaryDirectory() as folder:
            path = Path(folder)/'video.csv'
            text = ('elapsed_ms,total_pss_kib,graphics_kib\n'
                    '100,2048,1024\n1100,2048,1024\n2100,3072,1024\n'
                    '3100,8192,4096\n4100,7168,6144\n')
            path.write_text(text)
            self.assertIn('delta_mib=+6.00 graphics_at_max_mib=4.00 graphics_delta_mib=+3.00',
                          review_trace(path))
            for time in ('3100', '6200'):
                path.write_text(text.replace('4100', time))
                with self.assertRaises(ValueError):
                    review_trace(path)

    def test_lifecycle(self):
        events = ['label=Enable samples paused=False', 'banner requested',
                  'label=Full screen paused=False', 'banner released', 'interstitial requested',
                  'interstitial shown', 'interstitial closed', 'label=Video paused=False',
                  'video earned', 'label=Turn off paused=False']
        check_lifecycle(events)
        for bad in [events[:3]+events[4:], events[:1]+['interstitial requested']+events[1:],
                    events[:3]+[events[4], events[3]]+events[5:], events+['interstitial requested']]:
            with self.assertRaises(ValueError):
                check_lifecycle(bad)


if __name__ == '__main__':
    unittest.main()

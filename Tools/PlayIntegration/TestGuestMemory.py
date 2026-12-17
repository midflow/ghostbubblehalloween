import unittest

from CheckGuestSession import check_lifecycle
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

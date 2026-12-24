import unittest
from pathlib import Path
from ump_emulator import debug_java, run


class PrivacyProbe(unittest.TestCase):
    def test_both_ump_requests_only(self):
        source = (Path(__file__).resolve().parents[1] / 'PlayIntegration/GuestAds.java').read_text()
        for region in ('EEA', 'REGULATED_US_STATE'):
            result = debug_java(source, region)
            self.assertEqual(result.count('DEBUG_GEOGRAPHY_' + region), 2)
            self.assertEqual(result.count('TEST+"'), 3)
            self.assertNotIn('.reset()', result)
        with self.assertRaises(ValueError):
            debug_java(source.replace('TEST+"', 'LIVE+"'), 'EEA')
        with self.assertRaises(ValueError):
            debug_java(source, 'UNKNOWN')

    def test_physical_device_rejected_before_adb(self):
        with self.assertRaisesRegex(ValueError, 'Emulator only'):
            run(None, None, 'physical', 'EEA')

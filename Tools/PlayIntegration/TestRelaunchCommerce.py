"""Protect the private QA build from live ad inventory and SKU drift."""
import csv
from decimal import Decimal
from pathlib import Path
import re
import unittest

from CheckSandbox import required_products


HERE = Path(__file__).resolve().parent
SOURCE = HERE.parents[1]


class RelaunchCommerce(unittest.TestCase):
    def test_catalog_matches_grants(self):
        path = SOURCE / 'docs/relaunch/IAP_PRODUCT_CATALOG.csv'
        with path.open(encoding='utf-8-sig', newline='') as file:
            rows = list(csv.DictReader(file))
        self.assertEqual({r['product_id'] for r in rows}, required_products())
        self.assertEqual(len(rows), 4)
        self.assertEqual(len({r['purchase_option_id'] for r in rows}), 4)
        for r in rows:
            self.assertNotIn(None, r)
            self.assertTrue(all(v and v.strip() for v in r.values()))
            _, kind, units = r['product_id'].split('.')
            self.assertEqual(r['quantity'], units)
            self.assertEqual(r['effect'], {'coins':'coins', 'continue':'tickets'}[kind])
            self.assertEqual((r['type'],r['consumable']), ('INAPP','true'))
            self.assertRegex(r['purchase_option_id'], r'^[a-z0-9][a-z0-9-]{0,62}$')
            self.assertEqual((r['option_type'],r['legacyCompatible'],r['multiQuantityEnabled']),
                             ('Buy','true','false'))
            self.assertGreater(Decimal(r['suggested_usd']), 0)

    def test_guest_uses_google_sample_ids(self):
        java = (HERE / 'GuestAds.java').read_text()
        manifest = (HERE / 'GuestManifest.xml').read_text()
        self.assertEqual(re.findall(r'ca-app-pub-[\d~/]+', manifest),
                         ['ca-app-pub-3940256099942544~3347511713'])
        self.assertEqual(re.findall(r'ca-app-pub-[\d~/]+', java),
                         ['ca-app-pub-3940256099942544/'])
        self.assertCountEqual(re.findall(r'TEST\s*\+\s*"(\d+)"', java),
                              ['6300978111','1033173712','5224354917'])


if __name__ == '__main__':
    unittest.main()

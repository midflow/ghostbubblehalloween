import unittest

from CheckSandbox import PACKAGE, catalog_errors, games, required_products
from CheckResources import template


class SandboxContract(unittest.TestCase):
    def setUp(self):
        self.products = []
        self.data = dict(oneTimeProducts=self.products)
        for sku in sorted(required_products()):
            config = dict(regionCode='VN', availability='AVAILABLE',
                          price=dict(currencyCode='VND', units='12000'))
            option = dict(state='ACTIVE', buyOption=dict(legacyCompatible=True), regionalPricingAndAvailabilityConfigs=[config])
            self.products.append(dict(packageName=PACKAGE, productId=sku, purchaseOptions=[option]))
        self.option = option
        self.config = config

    def test_catalog(self):
        self.assertEqual(required_products(), {'gb.coins.100', 'gb.coins.500',
                                               'gb.continue.1', 'gb.continue.5'})
        self.assertEqual(catalog_errors(self.data, 'VN'), [])
        self.assertEqual(len(catalog_errors(self.data, 'US')), 4)
        self.products.pop()
        self.assertEqual(len(catalog_errors(self.data, 'VN')), 1)

    def test_reject_ambiguous_input(self):
        for bad in [dict(self.data, nextPageToken='next'),
                    dict(oneTimeProducts=self.products*2),
                    dict(oneTimeProducts=[dict(self.products[0], packageName='other')])]:
            with self.assertRaises(ValueError):
                catalog_errors(bad, 'VN')

    def test_options(self):
        for obj, key, bad in [(self.option, 'state', 'INACTIVE'),
                              (self.option, 'buyOption', dict(legacyCompatible=True, multiQuantityEnabled=True)),
                              (self.config, 'availability', 'NO_LONGER_AVAILABLE'),
                              (self.config, 'price', dict(units='0', currencyCode='VND')),
                              (self.config, 'price', dict(nanos=-1, currencyCode='VND'))]:
            before = obj[key]
            obj[key] = bad
            self.assertEqual(len(catalog_errors(self.data, 'VN')), 1)
            obj[key] = before
        del self.option['buyOption']
        self.option['rentOption'] = {}
        self.assertEqual(len(catalog_errors(self.data, 'VN')), 1)

    def test_unity_single_offer_lookup(self):
        # Even if the region is priced, the single-offer Unity converter cannot
        # return an option when Play has no backwards-compatible Buy.
        for missing in ({}, dict(legacyCompatible=False), dict(legacyCompatible="true")):
            self.option['buyOption'] = missing
            self.assertEqual(len(catalog_errors(self.data, 'VN')), 1)
        self.option['buyOption'] = dict(legacyCompatible=True)
        self.products[-1]['purchaseOptions'].append(dict(self.option))
        self.assertEqual(len(catalog_errors(self.data, 'VN')), 1)

    def test_project(self):
        mapping = template()
        xml = '<resources><string name="app_id">12345</string>'
        xml += f'<string name="package_name">{PACKAGE}</string>'
        for group in mapping.values():
            for name in group.values():
                xml += f'<string name="{name}">fake_{name}</string>'
        xml += '</resources>'
        games(xml, mapping, '12345\n')
        with self.assertRaises(ValueError):
            games(xml, mapping, '54321')


if __name__ == '__main__':
    unittest.main()

import unittest
from unittest.mock import patch
from InspectOrder import inspect_order, lookup


class OrderChecks(unittest.TestCase):
    def setUp(self):
        self.offer = dict(quantity=1, refundableQuantity=1, purchaseOptionId='buy-coins-100',
                          consumptionState='CONSUMPTION_STATE_CONSUMED')
        self.order = dict(testPurchaseContext={}, obfuscatedExternalAccountId='abc',
                          purchaseStateContext=dict(purchaseState='PURCHASED'),
                          productLineItem=[dict(productId='gb.coins.100', productOfferDetails=self.offer)])

    def verdict(self):
        return inspect_order(self.order, 'abc', 'gb.coins.100')

    def test_states(self):
        self.assertEqual(self.verdict(), 'TEST_CONSUMED')
        self.offer['consumptionState']='CONSUMPTION_STATE_YET_TO_BE_CONSUMED'
        self.assertEqual(self.verdict(), 'TEST_UNCONSUMED')
        for state in ['PENDING', 'CANCELLED']:
            self.order['purchaseStateContext']['purchaseState']=state
            self.assertEqual(self.verdict(), state)

    def test_refund_and_bad_quantity(self):
        for value in [True, 0, 2, None]:
            self.offer['quantity']=value
            self.assertEqual(self.verdict(),'REVIEW')
        self.offer.update(quantity=1, refundableQuantity=0)
        self.assertEqual(self.verdict(),'REVIEW_REFUND')

    def test_scope(self):
        self.assertEqual(inspect_order(self.order,'b','gb.coins.100'),'ACCOUNT_MISMATCH')
        self.assertEqual(inspect_order(self.order,'abc','gb.coins.500'),'CART_MISMATCH')
        self.order['productLineItem'] *= 2
        self.assertEqual(self.verdict(),'CART_MISMATCH')
        del self.order['testPurchaseContext']
        self.assertEqual(self.verdict(),'NOT_VERIFIED_TEST')

    @patch('InspectOrder.http.client.HTTPSConnection')
    def test_no_redirect_or_write(self, connection):
        client=connection.return_value
        client.getresponse.return_value.status=302
        with self.assertRaises(ValueError):
            lookup('fake','test/token')
        client.request.assert_called_once()
        self.assertEqual(client.request.call_args.args[0],'GET')
        self.assertTrue(client.request.call_args.args[1].endswith('/test%2Ftoken'))
        client.close.assert_called_once()

    @patch('InspectOrder._get')
    def test_void_review(self, read):
        from InspectOrder import inspect_with_voids
        def review(*pages):
            read.side_effect = (self.order, *pages)
            return inspect_with_voids('fake','test/token','abc','gb.coins.100')
        first = dict(voidedPurchases=[dict(purchaseToken='other')], tokenPagination=dict(nextPageToken='a+b'))
        self.assertEqual(review(first,dict(voidedPurchases=[dict(purchaseToken='test/token')])), 'REVIEW_VOIDED')
        self.assertIn('token=a%2Bb',read.call_args.args[1])
        self.assertEqual(review({}), 'TEST_CONSUMED_NO_MATCH_IN_WINDOW')
        with self.assertRaises(ValueError):
            review(first,first)
        self.order['obfuscatedExternalAccountId']='changed'
        self.assertEqual(review(), 'ACCOUNT_MISMATCH')

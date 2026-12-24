import json
import unittest
from unittest.mock import patch
from WalletSnapshot import digest
import ReviewHeldTest as r


class Review(unittest.TestCase):
    def setUp(self):
        self.owner='A'*64
        self.order=dict(sku='gb.coins.100',key=r.fingerprint('fake'),state=5,videoCoins=0,bonusDay=0)
        self.record=dict(owner=self.owner,schema=2,revision=1,coins=100,tickets=0,reviewRefund=False,orders=[self.order])
        self.data=dict(testPurchaseContext={},purchaseStateContext=dict(purchaseState='CANCELLED'),
                       obfuscatedExternalAccountId=self.owner,productLineItem=[dict(productId=self.order['sku'],
                       productOfferDetails=dict(purchaseOptionId='buy-coins-100',quantity=1))])

    def file(self):
        data=json.dumps(self.record).encode()
        return 'gb-'+digest(self.owner.encode())+'.a', digest(data).encode()+b'\n'+data

    def test_binding_and_conflict(self):
        before=self.file()
        self.assertEqual(r.held([before])[2], self.order['key'])
        self.order['key']=r.fingerprint('other')
        with self.assertRaises(ValueError):
            r.held([before,self.file()])
        for field,value in [('key','bad'),('state',6),('sku','gb.coins.500'),('videoCoins',100)]:
            with self.subTest(field=field),patch.dict(self.order,{field:value}),self.assertRaises(ValueError):
                r.held([self.file()])

    @patch('ReviewHeldTest.lookup')
    @patch('ReviewHeldTest._get')
    def test_match_and_mismatches(self,read,lookup):
        identity=r.held([self.file()])
        match=dict(voidedPurchases=[dict(purchaseToken='fake')])
        lookup.return_value=self.data
        read.side_effect=[dict(voidedPurchases=[dict(purchaseToken='other')],tokenPagination=dict(nextPageToken='next')),match]
        self.assertEqual(r.review('auth',identity),'MATCHED_CANCELLED_TEST')
        lookup.assert_called_once_with('auth','fake')
        read.side_effect=None
        read.return_value=match
        for field,value in [('obfuscatedExternalAccountId','wrong'),('testPurchaseContext',None),
                            ('purchaseStateContext',{}),('productLineItem',[])]:
            with patch.dict(self.data,{field:value}):
                self.assertEqual(r.review('auth',identity),'REVIEW_REQUIRED')
        offer = self.data['productLineItem'][0]['productOfferDetails']
        for field,value in [('quantity',True),('quantity',2),('purchaseOptionId','other'),('refundableQuantity',1)]:
            with patch.dict(offer,{field:value}):
                self.assertEqual(r.review('auth',identity),'REVIEW_REQUIRED')
        match['voidedPurchases'][0]['voidedQuantity']=1
        self.assertEqual(r.review('auth',identity),'REVIEW_REQUIRED')
        read.return_value={}
        self.assertEqual(r.review('auth',identity),'NO_MATCH_IN_WINDOW')
        read.return_value=dict(tokenPagination=dict(nextPageToken='same'))
        with self.assertRaises(ValueError):
            r.review('auth',identity)

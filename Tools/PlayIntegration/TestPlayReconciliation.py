import hashlib
from pathlib import Path
import sqlite3
import tempfile
import unittest
from unittest.mock import patch

import PlayReconciliation as audit


class ReviewChecks(unittest.TestCase):
    def setUp(self):
        tmp=tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.path=Path(tmp.name)/'orders.db'
        self.db=sqlite3.connect(self.path)
        self.addCleanup(self.db.close)
        audit.initialize(self.db)
        self.now=50*audit.DAY
        self.owner='tester'
        self.token='fake-private-test-token'
        self.sku='gb.coins.100'
        self.offer=dict(purchaseOptionId='buy-coins-100',quantity=1,refundableQuantity=1,
                        consumptionState='CONSUMPTION_STATE_CONSUMED')
        self.data=dict(testPurchaseContext={},purchaseStateContext=dict(purchaseState='PURCHASED'),
                       acknowledgementState='ACKNOWLEDGEMENT_STATE_ACKNOWLEDGED',
                       obfuscatedExternalAccountId=self.account(self.owner),
                       productLineItem=[dict(productId=self.sku, productOfferDetails=self.offer)])
        self.void=dict(purchaseToken=self.token,voidedTimeMillis=str(self.now-90000))

    def account(self,name):
        return hashlib.sha256(('gb-test-v3/'+name).encode()).hexdigest().upper()

    def run_check(self):
        with patch('PlayReconciliation.lookup',return_value=self.data):
            return audit.reconcile(self.db,'access',self.owner,self.token,self.sku)

    def test_durable_replay_and_account_conflict(self):
        self.assertEqual('TEST_CONSUMED',self.run_check())
        self.db.close()
        self.db=sqlite3.connect(self.path)
        self.addCleanup(self.db.close)
        self.assertEqual('TEST_CONSUMED',self.run_check())
        self.assertEqual(1,self.db.execute('SELECT count(*) FROM orders').fetchone()[0])
        self.assertNotIn(self.token.encode(),self.path.read_bytes())
        self.owner='other'
        self.assertEqual('ACCOUNT_MISMATCH',self.run_check())
        self.data['obfuscatedExternalAccountId']=self.account('other')
        self.assertEqual('TOKEN_CONFLICT',self.run_check())

    def test_reject_live_and_missing_acknowledgement(self):
        del self.data['testPurchaseContext']
        self.assertEqual('NOT_VERIFIED_TEST',self.run_check())
        self.data['testPurchaseContext']={}
        del self.data['acknowledgementState']
        self.assertEqual('REVIEW_ACKNOWLEDGEMENT',self.run_check())
        self.assertIsNone(self.db.execute('SELECT * FROM orders').fetchone())

    def test_late_pending_and_refunds(self):
        self.assertEqual('TEST_CONSUMED',self.run_check())
        self.data['purchaseStateContext']['purchaseState']='PENDING'
        self.assertEqual('REVIEW_REGRESSION',self.run_check())
        self.data['purchaseStateContext']['purchaseState']='PURCHASED'
        self.offer['refundableQuantity']=0
        self.assertEqual('REVIEW_REFUND',self.run_check())
        self.offer['refundableQuantity']=1
        self.assertEqual('REVIEW_REFUND',self.run_check())

    @patch('PlayReconciliation._get')
    def test_pregrant_void_and_gap(self,read):
        read.return_value=dict(voidedPurchases=[self.void])
        self.assertEqual(0,audit.sync_voids(self.db,'access',self.now))
        self.assertEqual('REVIEW_VOIDED',self.run_check())
        with self.assertRaises(ValueError):
            audit.sync_voids(self.db,'access',self.now+31*audit.DAY)

    @patch('PlayReconciliation._get')
    def test_interrupted_page_no_cursor_advance(self,read):
        self.run_check()
        page=dict(voidedPurchases=[self.void], tokenPagination=dict(nextPageToken='a+b'))
        read.side_effect=[page,TimeoutError()]
        with self.assertRaises(TimeoutError):
            audit.sync_voids(self.db,'access',self.now)
        self.assertIsNone(self.db.execute('SELECT * FROM checkpoint').fetchone())
        self.assertIn('token=a%2Bb',read.call_args.args[1])
        self.assertEqual('REVIEW_VOIDED',self.run_check())
        read.side_effect=[page,{}]
        self.assertEqual(0,audit.sync_voids(self.db,'access',self.now))
        self.assertEqual(self.now-60000,self.db.execute('SELECT through_ms FROM checkpoint').fetchone()[0])
        read.side_effect=[page,page]
        with self.assertRaises(ValueError):
            audit.sync_voids(self.db,'access',self.now+100000)
        self.assertEqual(self.now-60000,self.db.execute('SELECT through_ms FROM checkpoint').fetchone()[0])

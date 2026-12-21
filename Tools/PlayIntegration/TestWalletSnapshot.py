import json
import unittest
from WalletSnapshot import digest, summarize


def slot(amount, tickets=0, revision=1, suffix='a', key=None):
    owner = str(amount)
    record = dict(owner=owner, revision=revision, schema=2, reviewRefund=False,
                  coins=amount-30*tickets, tickets=tickets,
                  orders=[dict(sku='gb.coins.'+owner, state=6, key=key or owner)])
    body = json.dumps(record).encode()
    return 'gb-'+digest(owner.encode())+'.'+suffix, digest(body).encode()+b'\n'+body


class Snapshot(unittest.TestCase):
    def test_newest(self):
        for value in (100, 500):
            files = [slot(value, 1, 2, 'guard'), slot(100), slot(500)]
            self.assertEqual(summarize(files,value)[value]['coins'], value-30)

    def test_wrong_wallet_or_duplicate(self):
        for files in ([slot(100),slot(500,1)], [slot(100,2),slot(500)],
                      [slot(100,1),slot(500,key='100')], [slot(100),slot(100,1,1,'b'),slot(500)]):
            with self.assertRaises(ValueError):
                summarize(files,100)

    def test_tamper(self):
        name,data=slot(100)
        with self.assertRaises(ValueError):
            summarize([(name,data+b' '),slot(500)],None)

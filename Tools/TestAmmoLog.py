"""Exercise both input formats of the Android ammo validator."""
import unittest
from CheckAmmo import verify

class AmmoLog(unittest.TestCase):
    def test_logcat_and_plain(self):
        rows=[
            'GB_AMMO seq=1 current=3 next=2 cursor=2',
            'SHOT level=1 seed=1729 seq=1 color=3 aim=0,1',
            'GB_AMMO seq=2 current=2 next=1 cursor=3',
            'SHOT level=1 seed=1729 seq=2 color=2 aim=0,1'
        ]
        for prefix in ('','12-16 15:37:41.469  8424  8441 I Unity   : '):
            text='\n'.join(prefix+row for row in rows)
            self.assertEqual(verify(text),2)
            for wrong in ('current=4','cursor=2','color=1','next=3'):
                key=wrong.split('=')[0]
                old={'current':'current=2','cursor':'cursor=3','color':'color=2','next':'next=2'}[key]
                with self.assertRaises(ValueError):
                    verify(text.replace(old,wrong))
            for row in rows:
                with self.assertRaises(ValueError):
                    verify(text.replace(row,''))

if __name__=='__main__':
    unittest.main()

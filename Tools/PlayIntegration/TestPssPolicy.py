import unittest
from PssPolicy import within_budget


class PssPolicyTests(unittest.TestCase):
    def test_exact_limits(self):
        for ads, limit in [(False,300), (True,350)]:
            self.assertTrue(within_budget(limit*1024, ads=ads))
            self.assertFalse(within_budget(limit*1024+1, ads=ads))
        self.assertFalse(within_budget(330000))
        self.assertTrue(within_budget(330000, ads=True))

    def test_invalid(self):
        for bad in [0,-1,None,True,float('nan')]:
            with self.assertRaises(ValueError):
                within_budget(bad)

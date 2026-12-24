import unittest
from PssPolicy import within_budget


class PssPolicyTests(unittest.TestCase):
    def test_exact_limits(self):
        self.assertTrue(within_budget(300*1024))
        self.assertFalse(within_budget(300*1024+1))
        self.assertFalse(within_budget(330000))
        with self.assertRaises(TypeError):
            within_budget(330000, ads=True)

    def test_invalid(self):
        for bad in [0,-1,None,True,float('nan')]:
            with self.assertRaises(ValueError):
                within_budget(bad)

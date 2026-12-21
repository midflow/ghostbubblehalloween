import unittest
from ModeMemory import summary

class SwapTests(unittest.TestCase):
    base='TOTAL PSS: 123 Graphics: 12 Native Heap: 1 Java Heap: 2 Code: 3 Private Other: 5 '
    def test_preserve_labels(self):
        for counter in ('TOTAL SWAP PSS: 12','TOTAL SWAP (KB): 0'):
            self.assertEqual(summary(self.base+counter).splitlines()[-1],counter)
    def test_require_swap(self):
        with self.assertRaises(ValueError):
            summary(self.base)

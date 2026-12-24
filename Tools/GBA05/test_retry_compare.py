"""Negative controls for the device evidence gates, using synthetic records only."""
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from retry_compare import analyze, verify_resets


class RetryEvidence(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        self.path = self.root / "resets.txt"
        self.line = "GB_QA_RETRY grid=99 mode=Rescue stage=4 sequence=0 score=0 shots=15 flame=7 assisted=False"

    def test_variants(self):
        self.path.write_text(self.line + "\n" + self.line.replace("flame=7", "flame=8"))
        verify_resets(self.path, 2)

    def test_reject_missing_stale_or_wrong_reset(self):
        for old,new in [('grid=99','grid=100'), ('score=0','score=1'), ('sequence=0','sequence=7'),
                        ('stage=4','stage=5'), ('assisted=False','assisted=True'),
                        ('shots=15','shots=14'), ('flame=7','flame=0'), (self.line,'')]:
            with self.subTest(old=old), self.assertRaises(ValueError):
                self.path.write_text(self.line + "\n" + self.line.replace(old,new))
                verify_resets(self.path, 2)

    def test_no_stitching(self):
        with patch('retry_compare.summarize',return_value={'complete':False}), self.assertRaises(ValueError):
            analyze(self.root)


if __name__ == '__main__':
    unittest.main()

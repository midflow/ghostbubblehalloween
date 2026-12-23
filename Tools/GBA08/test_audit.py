"""Synthetic package tests. No service discovery, credentials or transactions."""
import unittest
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZipFile
from audit_player import audit, LIVE, PROBES, TEST_ID


class PlayerTest(unittest.TestCase):
    def verify(self,live,extra=b'',sample=None):
        with TemporaryDirectory() as folder:
            path=Path(folder)/('test.aab' if live else 'test.apk')
            root='base/' if live else ''
            with ZipFile(path,'w') as z:
                tags=('ThemeArt','AdventureArt','G07F','ApplyTheme')+(LIVE if live else PROBES)
                z.writestr(root+'assets/bin/Data/Managed/Metadata/global-metadata.dat',
                           ' '.join(tags).encode()+extra)
                z.writestr('base/manifest/AndroidManifest.xml' if live else 'AndroidManifest.xml',b'')
                z.writestr(root+'dex/classes.dex',TEST_ID if (not live if sample is None else sample) else b'')
                for s in ('libmain','libunity','libil2cpp'):
                    z.writestr(root+'lib/arm64-v8a/'+s+'.so',b'')
            audit(path)

    def test_expected_players(self):
        self.verify(True)
        self.verify(False)

    def test_instrumentation(self):
        for tag in PROBES:
            for enc in ('utf-8','utf-16le'):
                with self.subTest(tag=tag,encoding=enc), self.assertRaises(ValueError):
                    self.verify(True,tag.encode(enc))
        with self.assertRaises(ValueError):
            self.verify(False,b'PlayLicense')

    def test_inventory(self):
        for live in (False,True):
            with self.assertRaises(ValueError):
                self.verify(live,sample=live)

if __name__=='__main__':
    unittest.main()

"""Inspect the shipped player. Editor logs alone cannot prove branch exclusion."""
import sys
from zipfile import ZipFile
from pathlib import Path

PROBES = ('GB06_', 'GB_QA_', 'PairProbe', 'CupProbe', 'QaGuide', 'PAIR_READY',
          'DemoPanel', 'InspectStage', 'qaStage', 'GB_RELEASE_PROBE',
          'MemoryPlatform', 'get_BoundTest', 'testProfile', 'missing-qa',
          'Test ads', 'Play prices', 'Open test wallet', '1 test ticket',
          'QC thử', 'Mở ví thử', '1 vé thử', 'Chỉ dùng thẻ thử nghiệm',
          'QA test card only', 'test-wallet', 'test-seasons', 'gb-test-v3/',
          'QA preview • Tết 2027', 'QA practice • no rewards or save')
LIVE = ('ProductionShop', 'PlayLicense', 'PlayCatalog', 'PlayWallet')
TEST_ID = b'ca-app-pub-3940256099942544'


def audit(path):
    live = path.suffix=='.aab'
    if not live and path.suffix!='.apk':
        raise ValueError('Player required')
    root='base/' if live else ''
    with ZipFile(path) as z:
        data=z.read(root+'assets/bin/Data/Managed/Metadata/global-metadata.dat')
        def contains(key):
            return key.encode() in data or key.encode('utf-16le') in data
        for tag in ('ThemeArt','AdventureArt','G07F','ApplyTheme'):
            if not contains(tag):
                raise ValueError('Missing artwork binding '+tag)
        required=LIVE if live else ('CupProbe','PairProbe','DemoPanel','QaGuide')
        forbidden=PROBES if live else ('ProductionShop','PlayLicense')
        for tag in required:
            if not contains(tag):
                raise ValueError('Missing '+tag)
        for tag in forbidden:
            if contains(tag):
                raise ValueError('Wrong variant includes '+tag)
        libs={n for n in z.namelist() if n.startswith(root+'lib/') and n.endswith('.so')}
        if libs!={root+'lib/arm64-v8a/'+lib+'.so' for lib in ('libunity','libmain','libil2cpp')}:
            raise ValueError('Unexpected native payload')
        if (TEST_ID in z.read(root+'manifest/AndroidManifest.xml' if live else 'AndroidManifest.xml') or
            any(TEST_ID in z.read(n) for n in z.namelist() if n.endswith('.dex'))) == live:
            raise ValueError('Unexpected ad unit type')
        print(path.suffix, 'matched RC themes, expected variant, ad inventory and native payload')


if __name__=='__main__':
    for arg in sys.argv[1:]:
        audit(Path(arg))

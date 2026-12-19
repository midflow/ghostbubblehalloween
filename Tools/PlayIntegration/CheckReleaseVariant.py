"""Verify the actual emitted IL2CPP payload, including upload telemetry exclusion."""
from pathlib import Path
from zipfile import ZipFile
import sys

PROBE=(b'GB_CENSUS',b'GB_TAP scene',b'GB_PERF',b'GB_LAUNCH',b'-qaMemory')


def validate(path):
    path=Path(path)
    if path.suffix not in ('.apk','.aab'):
        raise ValueError('APK or AAB expected')
    upload=path.suffix=='.aab'
    root='base/' if upload else ''
    with ZipFile(path) as bundle:
        boot=bundle.read(root+'assets/bin/Data/boot.config')
        if b'player-connection-mode' in boot or b'wait-for-native-debugger=1' in boot:
            raise ValueError('debugging enabled')
        data=bundle.read(root+'assets/bin/Data/Managed/Metadata/global-metadata.dat')
        if any((tag in data)==upload for tag in PROBE):
            raise ValueError('incorrect diagnostic instrumentation for this variant')
        if any(n.lower().endswith(('.keystore','.jks','.p12','.pfx')) for n in bundle.namelist()):
            raise ValueError('unexpected key material')
    print('Upload instrumentation absent' if upload else 'Release QA instrumentation verified')


if __name__=='__main__':
    validate(sys.argv[1])

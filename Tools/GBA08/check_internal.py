"""Audit the emitted Internal AAB. Keep private IDs and the manifest out of reports."""
import os
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZipFile

from internal_manifest import app_id

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'PlayIntegration'))
import CheckInternal
import CheckReleaseVariant

A = CheckInternal.A
UNITS = {b'ca-app-pub-3940256099942544/' + suffix
         for suffix in (b'6300978111', b'1033173712', b'5224354917')}
REQUIRED = ('ThemeArt', 'AdventureArt', 'G07F', 'ApplyTheme', 'PlayCatalog', 'PlayWallet',
            'test-wallet', 'gb-test-v3/', 'DemoPanel', 'TestStore', 'gb.coins.100',
            'gb.coins.500', 'gb.continue.1', 'gb.continue.5')
FORBIDDEN = ('ProductionShop', 'ProductionCatalog', 'PlayLicense', 'CupProbe', 'PairProbe',
             'QaGuide', 'GB_RELEASE_PROBE', 'GB_QA_', 'MemoryPlatform')


def check_inventory(dex):
    found = set(re.findall(rb'ca-app-pub-[0-9]+/[0-9]+', dex))
    if found != UNITS:
        raise ValueError('Expected exactly the three Google demo placements')
    if b'com/midflow/qa/GuestAds;' not in dex:
        raise ValueError('Missing JNI bridge')


def check_payload(data):
    for marker in REQUIRED + FORBIDDEN:
        present = marker.encode() in data or marker.encode('utf-16le') in data
        if present != (marker in REQUIRED):
            raise ValueError('Incorrect Internal player binding: ' + marker)


def check_ump(xml, expected):
    root = ET.fromstring(xml)
    if any(node.get(A+'name', '').startswith('android.permission.ACCESS_ADSERVICES_')
           for node in root.findall('uses-permission')):
        raise ValueError('Unexpected AdServices permission')
    for field, value in [('APPLICATION_ID', expected), ('DELAY_APP_MEASUREMENT_INIT', 'true')]:
        entries = [node.get(A+'value') for node in root.findall('./application/meta-data')
                   if node.get(A+'name') == 'com.google.android.gms.ads.' + field]
        if entries != [value]:
            raise ValueError('Unexpected UMP configuration: ' + field)


def check(sdk, bundle):
    jdk = Path(os.environ['JAVA_HOME'])
    xml = subprocess.check_output([jdk/'bin/java', '-jar', jdk.parent/'Tools/bundletool-all-1.17.2.jar',
                                   'dump', 'manifest', '--bundle='+str(bundle), '--module=base'])
    project = subprocess.check_output(['strings', sdk/'Assets/Resources/PlayGamesSettings.asset'])
    project, = re.findall(rb'^[1-9][0-9]{5,18}$', project, re.M)
    CheckReleaseVariant.validate(bundle)
    check_ump(xml, app_id(sdk))
    with ZipFile(bundle) as z:
        data = z.read('base/assets/bin/Data/Managed/Metadata/global-metadata.dat')
        season=os.environ.get("GB_INTERNAL_TET")=="1"
        version = int(os.environ.get("GB_INTERNAL_TET_CODE", "15")) if season else 14
        CheckInternal.validate(xml, project.decode(), data, version)
        check_payload(data)
        check_inventory(b'\0'.join(z.read(n) for n in z.namelist() if n.endswith('.dex')))
    if season:
        print(f'Internal {version} verified offline: Tết route, 4 consumables, PGS metadata, UMP, demo units')
        return
    print('Internal 14 verified: PGS identity, isolated wallet, 4 SKUs, UMP identity, 3 demo units, no production shop or probes')


if __name__ == '__main__':
    check(*map(Path, sys.argv[1:]))

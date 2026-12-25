"""Audit the production Tết bundle without printing its advertising configuration."""
import json
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZipFile


def audit(bundle, config, java):
    approved = json.loads(config.read_text())
    app = 'com.midflow.ghostbubble'
    android = '{http://schemas.android.com/apk/res/android}'
    tool = java.parent.parent.parent / 'Tools/bundletool-all-1.17.2.jar'
    subprocess.run([str(java), '-jar', str(tool), 'validate', '--bundle='+str(bundle)], check=True,
                   stdout=subprocess.DEVNULL)
    xml = subprocess.check_output([str(java), '-jar', str(tool), 'dump', 'manifest',
                                   '--bundle='+str(bundle), '--module=base'])
    manifest = ET.fromstring(xml)
    if (manifest.get('package'), manifest.get(android+'versionCode')) != (app, '18'):
        raise ValueError('Wrong app or production version')
    metadata = [n.get(android+'value') for n in manifest.findall('./application/meta-data')
                if n.get(android+'name') == 'com.google.android.gms.ads.APPLICATION_ID']
    if metadata != [approved['app']]:
        raise ValueError('Unexpected advertising application')
    permissions = [p.get(android+'name') for p in manifest.findall('uses-permission')]
    for name in ('com.google.android.gms.permission.AD_ID', 'com.android.vending.BILLING'):
        if permissions.count(name) != 1:
            raise ValueError('Missing or duplicate permission '+name)
    with ZipFile(bundle) as archive:
        dll = archive.read('base/assets/bin/Data/Managed/Metadata/global-metadata.dat')
        dex = b'\0'.join(archive.read(n) for n in archive.namelist() if n.endswith('.dex'))
    found = set(re.findall(rb'ca-app-pub-[0-9]+/[0-9]+', dex))
    expected = {approved[slot].encode() for slot in ('banner', 'interstitial', 'rewarded')}
    if found != expected or b'GB_SAMPLE' in dex:
        raise ValueError('Unexpected advertising placement or sample logging')
    for marker in ('gba_tet_2027', 'play-seasons', 'SeasonReceipts', 'OpenTet'):
        if not any(marker.encode(e) in dll for e in ('utf-8', 'utf-16le')):
            raise ValueError('Missing seasonal purchase binding '+marker)
    print('Production 18: manifest, commercial ad placements and Tết purchase binding verified')


if __name__ == '__main__':
    audit(*map(Path, sys.argv[1:]))

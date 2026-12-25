"""Validate the internal sign-in build using bundletool dump manifest output."""
import argparse
from pathlib import Path
import re
import xml.etree.ElementTree as ET
from zipfile import ZipFile

A = '{http://schemas.android.com/apk/res/android}'
GAMES = 'com.google.android.gms.games.'


def validate(xml, project, payload, code=2):
    root = ET.fromstring(xml)
    if not re.fullmatch('[1-9][0-9]{5,18}', project):
        raise ValueError('invalid project')
    if root.get('package') != 'com.midflow.ghostbubble' or code not in (2, 3, 4, 5, 6, 7, 8, 13, 14, 15, 16) or root.get(A+'versionCode') != str(code):
        raise ValueError('unexpected internal build')
    app = root.find('application')
    if app is None or app.get(A+'debuggable', 'false') != 'false':
        raise ValueError('expected release application')
    ids = [e.get(A+'value') for e in app.findall('meta-data') if e.get(A+'name') == GAMES+'APP_ID']
    # bundletool retains the plugin's Unicode escape in the raw XML. Check
    # the compiled string independently with aapt in verify-internal.sh.
    if ids != [r'\u003' + project]:
        raise ValueError('project metadata mismatch')
    providers = [e for e in app.findall('provider') if e.get(A+'name') == GAMES+'provider.PlayGamesInitProvider']
    if len(providers) != 1 or providers[0].get(A+'enabled', 'true') != 'true':
        raise ValueError('missing games initialization')
    permissions = {e.get(A+'name') for e in root.findall('uses-permission')}
    if code == 4:
        if any(e.get(A+'name','').startswith('com.google.android.gms.ads.') for e in app.findall('meta-data')):
            raise ValueError('unexpected ads metadata')
        if b'Saved on this device' not in payload or any(m in payload for m in (b'GuestAds', b'Test grant confirmed', b'Test ads', b'Play prices', b'QA only')):
            raise ValueError('incorrect preview payload')
    if ('com.android.vending.BILLING' in permissions) != (code in (2, 3, 5, 6, 7, 8, 13, 14, 15, 16)) or 'com.google.android.gms.permission.AD_ID' in permissions:
        raise ValueError('unexpected billing or advertising permissions')
    if (b'QA test card only' in payload) != (code in (3, 5, 6, 7, 8, 13, 14, 15, 16)):
        raise ValueError('checkout variant mismatch')
    if code in (5, 6, 7, 8, 13, 14, 15, 16) and (b'1 test ticket' not in payload or b'Do not repurchase' not in payload):
        raise ValueError('missing commerce recovery UI')
    if code in (6, 7, 8, 13, 14, 15, 16) and b'permitted' not in payload:
        raise ValueError('missing deferred initialization bridge')
    if code in (7, 8, 13, 14, 15, 16) and any(marker not in payload for marker in (b'Reward saved', b'Checkout stopped')):
        raise ValueError('missing commerce feedback')
    if code in (8, 13, 14, 15, 16) and any(marker not in payload for marker in (b'Ad privacy choices', b'reviewPrivacy', b'launchPrivacy', b'Contact and deletion')):
        raise ValueError('privacy center missing')
    if code in (14, 15, 16) and b'Funds held' not in payload:
        raise ValueError('missing order recovery UI')
    if code in (15, 16) and any(x not in payload for x in (b'gba_tet_2027', b'test-seasons', b'OpenTet', b'SeasonReceipts')):
        raise ValueError('seasonal entitlement path missing')
    if b'Signed in ' not in payload or b'Play Games not configured' in payload:
        raise ValueError('incorrect sign-in implementation')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('bundle', type=Path)
    parser.add_argument('manifest', type=Path)
    parser.add_argument('project')
    parser.add_argument("--code", type=int, default=2)
    args = parser.parse_args()
    with ZipFile(args.bundle) as archive:
        validate(args.manifest.read_bytes(), args.project,
                 archive.read('base/assets/bin/Data/Managed/Metadata/global-metadata.dat'), args.code)
    print('Internal manifest and sign-in payload verified. Live authentication and purchases untested.')

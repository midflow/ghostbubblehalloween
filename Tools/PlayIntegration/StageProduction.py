"""Materialize the public Play license and the three AdMob placements in an isolated host."""
import base64
import json
import re
import sys
from pathlib import Path


def stage(config, host):
    src = Path(__file__).resolve().parent
    if Path('Builds').resolve() not in host.parents or host.name != 'sdk':
        raise ValueError('Expected a disposable build host')
    assets = host / 'Assets'
    lib = assets / 'Plugins/Android/GooglePlayGamesManifest.androidlib'
    data = json.loads(config.read_text())
    match = re.fullmatch(r'(ca-app-pub-\d{16})~\d{10}', data['app'])
    sample = 'ca-app-pub-3940256099942544'
    if not match or match[1] == sample:
        raise ValueError('Missing live Android app')
    units = [data[k] for k in ('banner', 'interstitial', 'rewarded')]
    if len(set(units)) != 3 or not all(re.fullmatch(match[1]+r'/\d{10}', u) for u in units):
        raise ValueError('Expected three distinct placements from the same publisher')
    key = data['license']
    if not base64.b64decode(key, validate=True).startswith(bytes.fromhex('30820122300d06092a864886f70d010101')) or len(key)!=392:
        raise ValueError('Play public licensing key required')
    java = (src/'GuestAds.java').read_text()
    java = java.replace('    private static final String TEST="'+sample+'/";', '')
    for suffix, unit in zip(('6300978111','1033173712','5224354917'),units):
        old = 'TEST+"'+suffix+'"'
        if java.count(old)!=1:
            raise ValueError('Unexpected ad template')
        java = java.replace(old, '"'+unit+'"')
    java = java.replace('android.util.Log.i("GB_SAMPLE",name);','')
    manifest = (src/'GuestManifest.xml').read_text().replace(sample+'~3347511713',data['app'])
    if sample in manifest+java or manifest.count(data['app'])!=1:
        raise ValueError('Unexpected ad metadata')
    (lib/'AndroidManifest.xml').write_text(manifest)
    (lib/'src/main/java/com/midflow/qa/GuestAds.java').write_text(java)
    (assets/'PlayLicense.cs').write_text('internal static class PlayLicense { internal const string PublicKey="'+key+'"; }\n')


if __name__ == '__main__':
    stage(Path(sys.argv[1]), Path(sys.argv[2]).resolve())

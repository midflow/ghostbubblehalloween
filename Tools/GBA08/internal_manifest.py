"""Reuse the private app ID only. Never copy units, licenses or other private SDK metadata."""
import re
import sys
from pathlib import Path

SAMPLE = 'ca-app-pub-3940256099942544~3347511713'
APP = r'ca-app-pub-[0-9]{16}~[0-9]{10}'


def app_id(sdk):
    source = sdk / 'Assets/Plugins/Android/GooglePlayGamesManifest.androidlib/AndroidManifest.xml'
    ids = re.findall(APP, source.read_text())
    if len(ids) != 1 or ids[0] == SAMPLE:
        raise ValueError('Expected a single configured app ID for UMP')
    return ids[0]


if __name__ == '__main__':
    template = (Path(__file__).resolve().parents[1] / 'PlayIntegration/GuestManifest.xml').read_text()
    if template.count(SAMPLE) != 1:
        raise ValueError('Review the guest template before use')
    with Path(sys.argv[2]).open('x') as target:
        target.write(template.replace(SAMPLE, app_id(Path(sys.argv[1]))))

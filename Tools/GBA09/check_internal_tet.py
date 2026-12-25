"""Check a signed Internal 15 bundle against its own isolated Unity export."""
import os
from pathlib import Path
import re
import subprocess
import sys
from zipfile import ZipFile


def audit(sdk, out):
    upload = out / 'upload'
    signed = upload / 'GhostBubble-Upload-Signed.aab'
    original = upload / 'launcher/build/outputs/bundle/release/launcher-release.aab'
    env = dict(os.environ, GB_INTERNAL_TET='1')
    subprocess.run([sys.executable, '-B', 'Tools/GBA08/check_internal.py', sdk, signed],
                   check=True, env=env)
    with ZipFile(original) as src, ZipFile(signed) as dst:
        if dst.testzip() or len(set(dst.namelist())) != len(dst.namelist()):
            raise ValueError('Signed bundle corrupt or duplicate paths')
        extra = set(dst.namelist()) - set(src.namelist())
        if not any(n.endswith('.RSA') for n in extra) or any(
                not re.fullmatch(r'META-INF/(MANIFEST.MF|[\w-]+\.(SF|RSA))', n) for n in extra):
            raise ValueError('Unexpected signature contents')
        for name in src.namelist():
            if name != 'META-INF/MANIFEST.MF' and src.read(name) != dst.read(name):
                raise ValueError('Changed payload ' + name)
    cpp = out / 'sdk/Library/Bee/artifacts/Android/il2cppOutput/cpp'
    code = '\n'.join(p.read_text() for p in cpp.glob('Assembly-CSharp*.cpp'))
    for fn in ('TetEvent_get_Preview', 'TetEvent_RescuePreview', 'VillageScreen_SealPreview'):
        bodies = re.findall(r'bool '+fn+r'_m\w+ \([^\n]*\)\s*\{(.*?)\n\}', code, re.S)
        if len(bodies) != 1 or re.sub(r'\s+', '', bodies[0]) != '{return(bool)0;}':
            raise ValueError('Unexpected preview function ' + fn)
    print('Internal 15 signed payload matches unsigned export. Guest, Rescue and Seal shortcuts disabled.')


if __name__ == '__main__':
    audit(*map(Path, sys.argv[1:]))

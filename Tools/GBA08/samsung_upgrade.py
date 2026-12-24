"""Read-only evidence of a Play update. Never interact with accounts or mutate the device."""
import argparse
import json
import os
import re
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

PACKAGE = 'com.midflow.ghostbubble'
MODEL = 'SM-G998B'


def shell(*args):
    return subprocess.check_output(['adb', '-d', 'shell', *args], text=True, timeout=20).strip()


def version(listing):
    for line in listing.splitlines():
        fields = line.split()
        if not fields or fields[0] != 'package:' + PACKAGE:
            continue
        if 'installer=com.android.vending' not in fields:
            raise ValueError('Not installed by Google Play')
        code, = [x.split(':')[1] for x in fields if x.startswith('versionCode:')]
        return int(code)
    raise ValueError('Play package is absent. A side-by-side QA install cannot be the baseline.')


def signer():
    base, = [v[8:] for v in shell('pm', 'path', '--user', 'current', PACKAGE).splitlines()
             if re.fullmatch(r'package:/data/app/[a-zA-Z0-9_=/~.+-]+/base\.apk', v)]
    android = Path(os.getenv('ANDROID_HOME', Path.home()/'Library/Android/sdk'))
    with TemporaryDirectory() as temp:
        path = Path(temp)/'base.apk'
        with path.open('xb') as f:
            subprocess.run(['adb', '-d', 'exec-out', 'cat', base], check=True, stdout=f, timeout=90)
        output = subprocess.check_output([android/'build-tools/36.0.0/apksigner',
                                          'verify', '--print-certs', path], text=True)
    digest, = re.findall(r'^Signer #1 certificate SHA-256 digest: ([0-9a-fA-F]{64})$', output, re.M)
    return digest.lower()


def installed():
    return version(shell('pm', 'list', 'packages', '-i', '--show-versioncode', '--user', 'current', PACKAGE))


def install_times(dump, user):
    block = dump.split('Package [' + PACKAGE + '] (', 1)[1].split('Package [', 1)[0]
    sections = re.split(r'(?m)^\s*User (\d+):', block)
    current = '\n'.join(part for uid, part in zip(sections[1::2], sections[2::2]) if uid == user)
    first = re.search(r'\bfirstInstallTime=([0-9-]+ [0-9:]+)', current)
    if not first:  # Older Android builds report one package-wide timestamp.
        first = re.search(r'\bfirstInstallTime=([0-9-]+ [0-9:]+)', sections[0])
    last = re.search(r'\blastUpdateTime=([0-9-]+ [0-9:]+)', sections[0])
    if not first or not last:
        raise ValueError('Install history missing for current Android user')
    return first[1], last[1]


def snapshot(expected):
    if shell('getprop', 'ro.product.model') != MODEL or installed() != expected:
        raise ValueError(f'Requires {MODEL}, Play version {expected}')
    user = shell('am', 'get-current-user')
    first, last = install_times(shell('dumpsys', 'package', PACKAGE), user)
    digest = signer()
    if installed() != expected or shell('am', 'get-current-user') != user:
        raise ValueError('Package changed during capture')
    return dict(package=PACKAGE, model=MODEL, version=expected, installer='com.android.vending',
                firstInstallTime=first, lastUpdateTime=last, signer=digest)


def compare(before, after, pair=(11, 13)):
    if pair not in ((11, 13), (13, 14)) or (before['version'], after['version']) != pair or any(
            before[k] != after[k] for k in ('package', 'model', 'installer', 'firstInstallTime', 'signer')):
        raise ValueError('Wrong versions, reinstall, signing mismatch or installer changed')
    if after['lastUpdateTime'] <= before['lastUpdateTime']:
        raise ValueError('Update timestamp did not advance')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('phase', choices=['before', 'after'])
    parser.add_argument('directory', type=Path)
    parser.add_argument('--target', type=int, choices=(13, 14), default=13)
    args = parser.parse_args()
    pair = (11, 13) if args.target == 13 else (13, 14)
    args.directory.mkdir(parents=True, exist_ok=True)
    evidence = snapshot(pair[0] if args.phase == 'before' else pair[1])
    if args.phase == 'after':
        compare(json.loads((args.directory/'before.json').read_text()), evidence, pair)
    with (args.directory/(args.phase+'.json')).open('x') as out:
        json.dump(evidence, out, indent=2)
    print('Recorded Play version', evidence['version'], '• Check save data and services separately.')

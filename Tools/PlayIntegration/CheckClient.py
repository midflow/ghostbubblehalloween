"""Offline Android OAuth client preflight. Never print identifiers or certificate data."""
import argparse
from pathlib import Path
import re
import subprocess

PACKAGE='com.midflow.ghostbubblehalloween'

def identity(apk,tools):
    signature=subprocess.check_output([tools/'apksigner','verify','--print-certs',apk],text=True)
    manifest=subprocess.check_output([tools/'aapt','dump','badging',apk],text=True)
    return parse(signature,manifest)

def parse(signature,manifest):
    sha1=re.findall(r'^Signer #\d+ certificate SHA-1 digest: ([0-9a-fA-F]{40})$',signature,re.M)
    sha256=re.findall(r'^Signer #\d+ certificate SHA-256 digest: ([0-9a-fA-F]{64})$',signature,re.M)
    if len(sha1)!=1 or len(sha256)!=1:
        raise ValueError('expected exactly one verified signer')
    if re.findall(r"^package: name='([^']+)'",manifest,re.M)!=[PACKAGE]:
        raise ValueError('unexpected QA package')
    return sha1[0].lower(),sha256[0].lower()

def check_client(actual,expected):
    digest=expected.strip().lower()
    if not re.fullmatch(r'(?:[a-f0-9]{2}:){19}[a-f0-9]{2}|[a-f0-9]{40}',digest):
        raise ValueError('expected a single SHA-1 fingerprint')
    if digest.replace(':','')!=actual[0]:
        raise ValueError('Android client certificate mismatch')

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('apk',type=Path)
    parser.add_argument('tools',type=Path)
    parser.add_argument('--previous',type=Path)
    parser.add_argument('--client-sha1-file',type=Path)
    args=parser.parse_args()
    actual=identity(args.apk,args.tools)
    if args.previous and identity(args.previous,args.tools)!=actual:
        raise ValueError('QA signer changed')
    print('Verified QA package and signature.'+(' Same certificate as previous QA.' if args.previous else ''))
    if args.client_sha1_file:
        check_client(actual,args.client_sha1_file.read_text())
        print('Matches supplied Android client fingerprint. Live OAuth untested.')
    else:
        print('OAuth comparison NOT_RUN. No client fingerprint provided.')

"""Read only the two existing QA coin wallets. Emit no account or order identifiers."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess

ROOT = '/sdcard/Android/data/com.midflow.ghostbubble/files/test-wallet'


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def latest_profiles(files):
    latest = {}
    for name, data in files:
        match = re.fullmatch(r'gb-([0-9A-F]{64})\.(a|b|guard)', name)
        if not match:
            continue
        signature, _, body = data.partition(b'\n')
        if signature != digest(body).encode() or len(data)>262144:
            raise ValueError('Invalid wallet checksum')
        record = json.loads(body)
        owner = record['owner']
        if digest(owner.encode()) != match[1] or record['schema'] != 2:
            raise ValueError('Wallet mismatch')
        prior = latest.get(owner)
        if prior and prior['revision']==record['revision'] and prior!=record:
            raise ValueError('Conflicting wallet copies')
        if not prior or prior['revision']<record['revision']:
            latest[owner]=record
    return latest


def summarize(files, exchanged):
    latest = latest_profiles(files)
    if len(latest)!=2:
        raise ValueError('Expected exactly two QA profiles')
    result, keys = {}, set()
    for record in latest.values():
        if len(record['orders'])!=1 or record['reviewRefund']:
            raise ValueError('Unexpected history or refund review')
        order = record['orders'][0]
        amount = {'gb.coins.100':100,'gb.coins.500':500}.get(order['sku'])
        if not amount or amount in result or order['state']!=6 or not order['key'] or order['key'] in keys:
            raise ValueError('Unexpected or duplicate order')
        keys.add(order['key'])
        count = int(exchanged==amount)
        if (record['coins'],record['tickets'])!=(amount-30*count,count):
            raise ValueError('Unexpected balance')
        result[amount] = dict(coins=record['coins'],tickets=record['tickets'],confirmed=1)
    return result


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--version',type=int,choices=[3,5],required=True)
    parser.add_argument('--exchanged',type=int,choices=[100,500])
    args=parser.parse_args()

    def read(*command):
        return subprocess.run([Path.home()/'Library/Android/sdk/platform-tools/adb','-d','exec-out',*command],
                              check=True,timeout=10,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL).stdout

    info=read('dumpsys','package','com.midflow.ghostbubble').decode()
    if not re.search(r'\bversionCode='+str(args.version)+r'\s',info) or 'installerPackageName=com.android.vending' not in info:
        raise ValueError('Wrong version or installer')
    names=read('ls',ROOT).decode().splitlines()
    records=((n,read('cat',ROOT+'/'+n)) for n in names if re.fullmatch(r'gb-[0-9A-F]{64}\.(a|b|guard)',n))
    print(json.dumps(dict(play_version=args.version,wallets=summarize(records,args.exchanged)),sort_keys=True))


if __name__=='__main__':
    try:
        main()
    except Exception:
        raise SystemExit('Wallet snapshot failed. Check device, build, checksums and expected balances.')

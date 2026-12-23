"""Read-only operator check for the Internal 13/14 test wallet.

Never export the account, token, fingerprint, raw JSON or an authorization.
Neither a missing purchase nor an incomplete void window settles an order.
"""
import argparse
import base64
import getpass
import re
import subprocess
import sys
from pathlib import Path
from urllib.parse import urlencode

from WalletSnapshot import ROOT, latest_profiles
from PlayReconciliation import VOIDS, fingerprint
from InspectOrder import _get, inspect_order, lookup


def held(files):
    profiles = latest_profiles(files)
    if len(profiles) != 1:
        raise ValueError('Expected one sandbox profile')
    owner, profile = next(iter(profiles.items()))
    orders = profile['orders']
    if (not re.fullmatch('[0-9A-F]{64}', owner) or len(orders) != 1 or
            profile['reviewRefund'] or profile['coins'] != 100 or profile['tickets'] != 0):
        raise ValueError('Unexpected test profile')
    entry = orders[0]
    key = entry['key']
    if (entry['state'] != 5 or entry['sku'] != 'gb.coins.100' or
            entry['videoCoins'] != 0 or entry['bonusDay'] != 0 or
            len(base64.b64decode(key, validate=True)) != 32):
        raise ValueError('Expected one held Play grant')
    return owner, entry['sku'], key


def review(access, identity):
    if not re.fullmatch(r'[A-Za-z0-9_.~-]+', access):
        raise ValueError('Invalid authorization')
    owner, sku, key = identity
    page, seen = None, set()
    for _ in range(100):
        params = dict(type=0, maxResults=100, includeQuantityBasedPartialRefund='true')
        if page:
            params['token'] = page
        result = _get(access, VOIDS+urlencode(params))
        rows = result.get('voidedPurchases', [])
        if not isinstance(rows, list):
            raise ValueError('Invalid voids')
        for row in rows:
            token = row['purchaseToken']
            if fingerprint(token) != key:
                continue
            data = lookup(access, token)
            state = inspect_order(data, owner, sku)
            if state != 'CANCELLED' or 'voidedQuantity' in row:
                return 'REVIEW_REQUIRED'
            offer = data['productLineItem'][0].get('productOfferDetails')
            if (isinstance(offer, dict) and offer.get('purchaseOptionId') == 'buy-coins-100'
                    and type(offer.get('quantity')) is int and offer['quantity'] == 1
                    and type(offer.get('refundableQuantity', 0)) is int
                    and offer.get('refundableQuantity', 0) == 0
                    and 'preorderOfferDetails' not in offer and 'rentOfferDetails' not in offer):
                return 'MATCHED_CANCELLED_TEST'
            return 'REVIEW_REQUIRED'
        page = result.get('tokenPagination', {}).get('nextPageToken')
        if page is None:
            return 'NO_MATCH_IN_WINDOW'
        if not isinstance(page, str) or not page or page in seen:
            raise ValueError('Incomplete pagination')
        seen.add(page)
    raise ValueError('Incomplete window')


def connected():
    def read(*args):
        return subprocess.run([Path.home()/'Library/Android/sdk/platform-tools/adb','-d','exec-out',*args],
                              check=True, timeout=15, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL).stdout
    package = 'com.midflow.ghostbubble'
    listing = read('pm','list','packages','-i','--show-versioncode',package).decode()
    if not any(line.split()[:1]==['package:'+package] and 'installer=com.android.vending' in line.split()
               and 'versionCode:14' in line.split() for line in listing.splitlines()):
        raise ValueError('Requires Internal 14 from Play')
    names = read('ls',ROOT).decode().splitlines()
    return held((n,read('cat',ROOT+'/'+n)) for n in names if re.fullmatch(r'gb-[0-9A-F]{64}\.(a|b|guard)',n))


if __name__ == '__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--publisher', action='store_true')
    args=parser.parse_args()
    try:
        identity=connected()
        print('One isolated 100-coin grant held. No wallet changes.')
        if args.publisher:
            if not sys.stdin.isatty() or not sys.stderr.isatty():
                raise ValueError()
            outcome=review(getpass.getpass('Short-lived Publisher access token: '),identity)
            print(outcome)
            if outcome!='MATCHED_CANCELLED_TEST':
                sys.exit(2)
    except Exception:
        sys.exit('Review incomplete. Check Play installation, wallet copies and Publisher access.')

"""Operator-only read-only Play sandbox reconciliation. Never returns a grant decision."""
import csv
import getpass
import hashlib
import http.client
import json
from pathlib import Path
import re
import sys
from urllib.parse import quote

CATALOG = Path(__file__).resolve().parents[2] / 'docs/relaunch/IAP_PRODUCT_CATALOG.csv'
PATH = '/androidpublisher/v3/applications/com.midflow.ghostbubble/purchases/productsv2/tokens/'


def inspect_order(data, account, sku):
    with CATALOG.open(encoding='utf-8-sig') as source:
        options = {r['product_id']: r['purchase_option_id'] for r in csv.DictReader(source)}
    if not isinstance(data, dict) or not isinstance(data.get('testPurchaseContext'), dict):
        return 'NOT_VERIFIED_TEST'
    if not account or data.get('obfuscatedExternalAccountId') != account:
        return 'ACCOUNT_MISMATCH'
    lines = data.get('productLineItem')
    if (sku not in options or not isinstance(lines, list) or len(lines) != 1
            or not isinstance(lines[0], dict) or lines[0].get('productId') != sku):
        return 'CART_MISMATCH'
    context = data.get('purchaseStateContext')
    state = context.get('purchaseState') if isinstance(context, dict) else None
    if state in ('PENDING', 'CANCELLED'):
        return state
    offer = lines[0].get('productOfferDetails')
    if state != 'PURCHASED' or not isinstance(offer, dict):
        return 'REVIEW'
    if (offer.get('purchaseOptionId') != options[sku] or type(offer.get('quantity')) is not int
            or offer['quantity'] != 1 or 'preorderOfferDetails' in offer or 'rentOfferDetails' in offer):
        return 'REVIEW'
    refundable = offer.get('refundableQuantity')
    if type(refundable) is not int or refundable != 1:
        return 'REVIEW_REFUND'
    return {'CONSUMPTION_STATE_CONSUMED': 'TEST_CONSUMED',
            'CONSUMPTION_STATE_YET_TO_BE_CONSUMED': 'TEST_UNCONSUMED'}.get(offer.get('consumptionState'), 'REVIEW')


def lookup(access, token):
    if not re.fullmatch(r'[A-Za-z0-9_.~-]+', access) or not token or token in ('.','..'):
        raise ValueError()
    client = http.client.HTTPSConnection('androidpublisher.googleapis.com', timeout=12)
    try:
        client.request('GET', PATH+quote(token, safe=''), headers={'Authorization': 'Bearer '+access})
        response = client.getresponse()
        if response.status != 200:
            raise ValueError()
        return json.loads(response.read(65536))
    finally:
        client.close()


if __name__ == '__main__':
    if not sys.stdin.isatty() or not sys.stderr.isatty():
        sys.exit('Private terminal required')
    try:
        sku = input('Product ID: ').strip()
        player = getpass.getpass('Expected Play Games player ID: ').strip()
        if not player:
            raise ValueError()
        owner = hashlib.sha256(('gb-test-v3/'+player).encode()).hexdigest().upper()
        result = inspect_order(lookup(getpass.getpass('Short-lived Publisher access token: '),
                                      getpass.getpass('Play purchase token: ')), owner, sku)
    except Exception:
        sys.exit('Lookup unavailable. No action taken.')
    print(result)
    sys.exit(0 if result == 'TEST_CONSUMED' else 1)

"""Read-only, offline checks for a Google Play tester build. No network or tokens."""
import argparse
import json
from pathlib import Path
import re
import subprocess
import xml.etree.ElementTree as ET

from CheckClient import PACKAGE, check_client, identity
from CheckResources import unique, validate

HERE = Path(__file__).resolve().parent
LEDGER = HERE.parents[1] / 'Assets/SweetHalloween/Scripts/Progression/StoreLedger.cs'


def required_products():
    skus = dict(re.findall(r'(\w+)\s*=\s*"(gb\.[a-z]+\.\d+)"', LEDGER.read_text()))
    catalog = (HERE / 'PlayCatalog.cs').read_text()
    names = re.findall(r'new\(StoreLedger\.(\w+),\s*ProductType.Consumable\)', catalog)
    if set(skus) != set(names) or len(names) != 4 or len(set(skus.values())) != 4:
        raise ValueError('catalog and ledger disagree')
    return set(skus.values())


def priced(money):
    if not isinstance(money, dict) or not re.fullmatch('[A-Z]{3}', money.get('currencyCode', '')):
        return False
    units, nanos = money.get('units', '0'), money.get('nanos', 0)
    return (isinstance(units, str) and re.fullmatch('[0-9]{1,19}', units)
            and int(units) <= 2**63-1 and type(nanos) is int and 0 <= nanos < 1000000000 and (int(units) > 0 or nanos > 0))


def catalog_errors(data, region):
    """One complete monetization.onetimeproducts.list response for this package."""
    if not re.fullmatch('[A-Z]{2}', region) or data.get('nextPageToken'):
        raise ValueError('expected a single complete catalog and a two-letter tester region')
    products = {}
    for item in data['oneTimeProducts']:
        sku = item['productId']
        if item['packageName'] != PACKAGE or sku in products:
            raise ValueError('unexpected package or duplicate product')
        products[sku] = item
    errors = []
    for sku in sorted(required_products()):
        if sku not in products:
            errors.append(sku + ' missing')
            continue
        eligible = 0
        for option in products[sku].get('purchaseOptions', []):
            if option.get('state') != 'ACTIVE' or 'buyOption' not in option:
                continue
            buy = option['buyOption']
            configs = [c for c in option.get('regionalPricingAndAvailabilityConfigs', [])
                       if c.get('regionCode') == region]
            if len(configs) != 1 or configs[0].get('availability') != 'AVAILABLE':
                continue
            if buy.get('multiQuantityEnabled', False) is not False:
                errors.append(sku + ' permits multiple units but fulfillment accepts one')
            # Unity IAP 5.6.2 ProductDetailsConverter uses the singular
            # getOneTimePurchaseOfferDetails, even with a recent Billing SDK.
            if buy.get('legacyCompatible') is True and priced(configs[0].get('price')):
                eligible += 1
        if eligible != 1:
            errors.append(sku + ' needs one active, available, priced legacyCompatible buy option in tester region')
    return errors


def read_json(path):
    return json.loads(path.read_text(encoding='utf-8-sig'), object_pairs_hook=unique)


def games(xml, mapping, project):
    validate(xml, mapping, PACKAGE)
    if ET.fromstring(xml).find("string[@name='app_id']").text.strip() != project.strip():
        raise ValueError('Play Games project number mismatch')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('apk', type=Path)
    parser.add_argument('tools', type=Path)
    parser.add_argument('--client-sha1-file', type=Path)
    parser.add_argument('--project-number-file', type=Path)
    parser.add_argument('--xml', type=Path)
    parser.add_argument('--mapping', type=Path)
    parser.add_argument('--products', type=Path)
    parser.add_argument('--region')
    args = parser.parse_args()
    try:
        signer = identity(args.apk, args.tools)
    except (OSError, ValueError, subprocess.CalledProcessError):
        print('BLOCKED package or APK signature verification failed')
        return 1
    print('Verified APK signature and QA package')
    blocked = False
    for name, inputs, check in (
        ('OAuth client certificate', [args.client_sha1_file],
         lambda: check_client(signer, args.client_sha1_file.read_text())),
        ('Games project and 42 IDs', [args.xml, args.mapping, args.project_number_file],
         lambda: games(args.xml.read_text(encoding='utf-8-sig'), read_json(args.mapping),
                       args.project_number_file.read_text())),
        ('Billing regional catalog', [args.products, args.region],
         lambda: catalog_errors(read_json(args.products), args.region)),
    ):
        if not all(inputs):
            print('BLOCKED', name, 'missing inputs')
            blocked = True
            continue
        try:
            errors = check()
        except (OSError, ValueError, KeyError, TypeError, AttributeError, ET.ParseError):
            errors = ['invalid, unreadable or mismatched input']
        if errors:
            print('BLOCKED', name, *errors, sep=' | ')
            blocked = True
        else:
            print('Offline match', name)
    print('Tester access, sign-in, device prices and payments NOT_RUN')
    return int(blocked)


if __name__ == '__main__':
    raise SystemExit(main())

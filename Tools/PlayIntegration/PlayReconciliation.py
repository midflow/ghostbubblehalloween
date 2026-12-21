"""Private operator tool. Read Google test orders and audit voids, never issue currency.

The journal is independent of the Unity sandbox wallet. Never accept a client
verdict or run this command on a player's device. No purchase token is persisted.
"""
import argparse
import base64
import getpass
import hashlib
import os
from pathlib import Path
import re
import sqlite3
import sys
import time
from urllib.parse import urlencode

from InspectOrder import inspect_order, lookup, _get

VOIDS = '/androidpublisher/v3/applications/com.midflow.ghostbubble/purchases/voidedpurchases?'
DAY = 86400000
OVERLAP = 3600000


def fingerprint(token):
    if not isinstance(token,str) or not token.strip() or token != token.strip():
        raise ValueError('missing token')
    return base64.b64encode(hashlib.sha256(token.encode()).digest()).decode()


def initialize(db):
    db.executescript("""
        CREATE TABLE IF NOT EXISTS orders(
            token_hash TEXT PRIMARY KEY, account TEXT NOT NULL, product TEXT NOT NULL,
            state TEXT NOT NULL, updated_ms INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS voids(
            token_hash TEXT PRIMARY KEY, void_ms INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS checkpoint(
            id INTEGER PRIMARY KEY CHECK(id=1), through_ms INTEGER NOT NULL);
    """)


def reconcile(db, access, player, token, sku):
    # Player comes from an independent operator record, never from the receipt.
    if not player or player != player.strip():
        raise ValueError('missing expected player')
    account = hashlib.sha256(('gb-test-v3/'+player).encode()).hexdigest().upper()
    key = fingerprint(token)
    data = lookup(access, token)
    state = inspect_order(data,account,sku)
    if state not in ('TEST_CONSUMED','TEST_UNCONSUMED','PENDING','CANCELLED','REVIEW_REFUND'):
        return state
    if state == 'TEST_CONSUMED' and data.get('acknowledgementState') != 'ACKNOWLEDGEMENT_STATE_ACKNOWLEDGED':
        return 'REVIEW_ACKNOWLEDGEMENT'
    with db:
        db.execute('BEGIN IMMEDIATE')
        old = db.execute('SELECT account,product,state FROM orders WHERE token_hash=?',(key,)).fetchone()
        if old and old[:2] != (account,sku):
            return 'TOKEN_CONFLICT'
        if db.execute('SELECT 1 FROM voids WHERE token_hash=?',(key,)).fetchone():
            state = 'REVIEW_VOIDED'
        if old:
            prior = old[2]
            if prior in ('REVIEW_VOIDED','REVIEW_REFUND','CANCELLED') and state != 'REVIEW_VOIDED':
                return prior
            if prior == 'TEST_CONSUMED' and state in ('TEST_UNCONSUMED','PENDING'):
                return 'REVIEW_REGRESSION'
            if prior == 'TEST_UNCONSUMED' and state == 'PENDING':
                return 'REVIEW_REGRESSION'
            if prior == state:
                return state
        db.execute('INSERT OR REPLACE INTO orders VALUES(?,?,?,?,?)',
                   (key,account,sku,state,int(time.time()*1000)))
    return state


def sync_voids(db,access,now):
    if not re.fullmatch(r'[A-Za-z0-9_.~-]+', access):
        raise ValueError('invalid authorization')
    last = db.execute('SELECT through_ms FROM checkpoint WHERE id=1').fetchone()
    # Leave room for clock skew at both ends of the Publisher window.
    end = now - 60000
    start = last[0]-OVERLAP if last else end-29*DAY
    if start < now-30*DAY or (last and last[0] > end):
        raise ValueError('coverage gap or backwards clock')
    page = None
    seen = set()
    count = 0
    while True:
        params = dict(type=0, maxResults=100, includeQuantityBasedPartialRefund='true')
        if page is None:
            params.update(startTime=start,endTime=end)
        else:
            params.update(token=page)
        data = _get(access,VOIDS+urlencode(params))
        rows = data.get('voidedPurchases',[])
        if not isinstance(rows,list):
            raise ValueError('invalid page')
        with db:
            for row in rows:
                key = fingerprint(row['purchaseToken'])
                stamp = int(row['voidedTimeMillis'])
                if stamp<=0 or stamp>now:
                    raise ValueError('invalid void timestamp')
                db.execute('INSERT OR IGNORE INTO voids VALUES(?,?)',(key,stamp))
                count += db.execute("""UPDATE orders SET state='REVIEW_VOIDED', updated_ms=?
                                    WHERE token_hash=? AND state!='REVIEW_VOIDED'""",(now,key)).rowcount
        # Page writes are repeatable. Only the complete window advances the cursor.
        page = data.get('tokenPagination',{}).get('nextPageToken')
        if page is None:
            break
        if not isinstance(page,str) or not page or page in seen or len(seen)>=999:
            raise ValueError('incomplete token pagination')
        seen.add(page)
    with db:
        db.execute("""INSERT INTO checkpoint VALUES(1,?) ON CONFLICT(id)
                    DO UPDATE SET through_ms=max(through_ms,excluded.through_ms)""",(end,))
    return count


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action',choices=['sync-voids','check-test','summary'])
    args = parser.parse_args()
    if not sys.stdin.isatty() or not sys.stderr.isatty():
        sys.exit('Private terminal required')
    os.umask(0o077)
    root = Path.home()/'Library/Application Support/GhostBubble/PublisherReview'
    root.mkdir(parents=True,exist_ok=True,mode=0o700)
    if root.is_symlink() or root.stat().st_mode & 0o077:
        sys.exit('Private directory required')
    db = sqlite3.connect(root/'sandbox.sqlite')
    try:
        initialize(db)
        if args.action == 'summary':
            for state,count in db.execute('SELECT state,count(*) FROM orders GROUP BY state'):
                print(state,count)
            print('Coverage through (UTC ms)',db.execute('SELECT max(through_ms) FROM checkpoint').fetchone()[0])
            return
        access = getpass.getpass('Short-lived Publisher credential: ')
        if args.action == 'sync-voids':
            print('New orders requiring review:',sync_voids(db,access,int(time.time()*1000)))
        else:
            player = getpass.getpass('Expected Play Games player ID: ')
            token = getpass.getpass('Play purchase token: ')
            print(reconcile(db,access,player,token,input('Product ID: ').strip()))
    finally:
        db.close()


if __name__ == '__main__':
    try:
        main()
    except Exception:
        sys.exit('Reconciliation incomplete. No grant or payment action. Review access and coverage.')

import unittest
import check_internal as audit
from samsung_upgrade import PACKAGE, compare, version, install_times


class InternalTests(unittest.TestCase):
    def test_inventory(self):
        bridge = b'Lcom/midflow/qa/GuestAds;'
        data = b'\0'.join(audit.UNITS) + b'\0' + bridge
        audit.check_inventory(data)
        for missing in [*audit.UNITS, bridge]:
            with self.assertRaises(ValueError):
                audit.check_inventory(data.replace(missing, b''))
        with self.assertRaises(ValueError):
            audit.check_inventory(data + b'\0ca-app-pub-1111111111111111/1111111111')

    def test_player(self):
        data = ' '.join(audit.REQUIRED).encode()
        audit.check_payload(data)
        for marker in audit.FORBIDDEN:
            with self.assertRaises(ValueError):
                audit.check_payload(data + marker.encode())
        for marker in audit.REQUIRED:
            with self.assertRaises(ValueError):
                audit.check_payload(data.replace(marker.encode(), b''))

    def test_consent(self):
        xml = '''<manifest xmlns:android="http://schemas.android.com/apk/res/android">
        <application>
        <meta-data android:name="com.google.android.gms.ads.APPLICATION_ID" android:value="configured"/>
        <meta-data android:name="com.google.android.gms.ads.DELAY_APP_MEASUREMENT_INIT" android:value="true"/>
        </application></manifest>'''
        audit.check_ump(xml, 'configured')
        for value in ('configured', 'true', 'APPLICATION_ID'):
            with self.assertRaises(ValueError):
                audit.check_ump(xml.replace(value, 'wrong'), 'configured')

    def test_play_package(self):
        qa = f'package:{PACKAGE}.qa versionCode:12  installer=null'
        play = f'package:{PACKAGE} versionCode:11  installer=com.android.vending'
        self.assertEqual(version(qa+'\n'+play), 11)
        for listing in (qa, play.replace('com.android.vending', 'null')):
            with self.assertRaises(ValueError):
                version(listing)

    def test_update(self):
        baseline = dict(package=PACKAGE, version=11, installer='com.android.vending', model='SM-G998B',
                        firstInstallTime='2026-12-01', lastUpdateTime='2026-12-01', signer='same')
        update = dict(baseline, version=13, lastUpdateTime='2026-12-02')
        compare(baseline, update)
        new = dict(update, version=14, lastUpdateTime='2026-12-03')
        compare(update, new, (13, 14))
        for candidate in [dict(new, signer='other'), dict(new, firstInstallTime='reinstall'), dict(new, version=15)]:
            with self.assertRaises(ValueError):
                compare(update, candidate, (13, 14))
        with self.assertRaises(ValueError):
            compare(update, new)
        for key in update:
            with self.assertRaises(ValueError):
                compare(baseline, dict(update, **{key: '0'}))

    def test_multiple_android_users(self):
        dump = f'''  Package [{PACKAGE}] (abc):
    lastUpdateTime=2026-12-12 12:00:00
    User 0:
      firstInstallTime=2026-12-01 11:00:00
    User 12:
      firstInstallTime=2026-12-09 11:01:00
    User 12: other package flags'''
        self.assertEqual(install_times(dump, '12')[0], '2026-12-09 11:01:00')
        with self.assertRaises(ValueError):
            install_times(dump, '4')

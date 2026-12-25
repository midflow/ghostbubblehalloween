import unittest
from CheckInternal import validate

XML = r"""<manifest xmlns:android="http://schemas.android.com/apk/res/android"
    package="com.midflow.ghostbubble" android:versionCode="2">
    <uses-permission android:name="com.android.vending.BILLING"/>
    <application>
      <meta-data android:name="com.google.android.gms.games.APP_ID" android:value="\u003123456"/>
      <provider android:name="com.google.android.gms.games.provider.PlayGamesInitProvider"/>
    </application></manifest>"""


class InternalBuild(unittest.TestCase):
    def test_internal(self):
        validate(XML, '123456', b'Signed in ')

    def test_wrong_variant(self):
        for before, after in [('123456', '123457'), (r'\u003', ''), ('PlayGamesInitProvider', 'removed'),
                              ('BILLING', 'other'), ('versionCode="2"', 'versionCode="1"'),
                              ('<application>', '<application android:debuggable="true">')]:
            with self.subTest(before=before), self.assertRaises(ValueError):
                validate(XML.replace(before, after), '123456', b'Signed in ')

    def test_checkout_variant(self):
        xml=XML.replace('versionCode="2"', 'versionCode="3"')
        payload=b'Signed in QA test card only'
        validate(xml,'123456',payload,3)
        for manifest,data,code in [(xml,b'Signed in ',3),(XML,payload,2),(xml,payload,2)]:
            with self.assertRaises(ValueError):
                validate(manifest,'123456',data,code)

    def test_seasonal_internal_is_separate(self):
        xml=XML.replace('versionCode="2"', 'versionCode="15"')
        legacy=(b'Signed in QA test card only 1 test ticket Do not repurchase permitted Reward saved '
                b'Checkout stopped Ad privacy choices reviewPrivacy launchPrivacy Contact and deletion Funds held')
        season=b'gba_tet_2027 test-seasons OpenTet SeasonReceipts'
        validate(xml,'123456',legacy+b' '+season,15)
        validate(xml.replace('"15"','"14"'),'123456',legacy,14)
        for marker in season.split()+[b'Funds held',b'QA test card only',b'reviewPrivacy']:
            with self.subTest(marker=marker), self.assertRaises(ValueError):
                validate(xml,'123456',(legacy+b' '+season).replace(marker,b''),15)

    def test_guest(self):
        with self.assertRaises(ValueError):
            validate(XML, '123456', b'Play Games not configured')

    def test_player_preview(self):
        billed=XML.replace('versionCode="2"', 'versionCode="4"')
        clean=billed.replace('<uses-permission android:name="com.android.vending.BILLING"/>','')
        ads=clean.replace('<application>', '<application><meta-data android:name="com.google.android.gms.ads.APPLICATION_ID"/>')
        payload=b'Signed in Saved on this device'
        validate(clean,'123456',payload,4)
        for manifest,data in [(billed,payload),(ads,payload),(clean,b'Signed in '),
                              (clean,payload+b'GuestAds'),(clean,payload+b'QA test card only')]:
            with self.assertRaises(ValueError):
                validate(manifest,'123456',data,4)

    def test_commerce_build(self):
        xml=XML.replace('versionCode="2"', 'versionCode="5"')
        payload=b'Signed in QA test card only 1 test ticket Do not repurchase'
        validate(xml,'123456',payload,5)
        for marker in [b'QA test card only',b'1 test ticket',b'Do not repurchase']:
            with self.assertRaises(ValueError):
                validate(xml,'123456',payload.replace(marker,b''),5)
        with self.assertRaises(ValueError):
            validate(xml.replace('BILLING','missing'),'123456',payload,5)

    def test_deferred_ads(self):
        xml=XML.replace('versionCode="2"', 'versionCode="6"')
        data=b'Signed in QA test card only 1 test ticket Do not repurchase'
        with self.assertRaises(ValueError):
            validate(xml,'123456',data,6)
        validate(xml,'123456',data+b' permitted',6)

    def test_commerce_feedback(self):
        xml=XML.replace('versionCode="2"', 'versionCode="7"')
        data=b'Signed in QA test card only 1 test ticket Do not repurchase permitted Reward saved Checkout stopped'
        validate(xml,'123456',data,7)
        for marker in [b'Reward saved',b'Checkout stopped',b'permitted']:
            with self.assertRaises(ValueError):
                validate(xml,'123456',data.replace(marker,b''),7)

    def test_privacy_center(self):
        xml=XML.replace('versionCode="2"', 'versionCode="8"')
        data=(b'Signed in QA test card only 1 test ticket Do not repurchase permitted Reward saved Checkout stopped '
              b'Ad privacy choices reviewPrivacy launchPrivacy Contact and deletion')
        validate(xml,'123456',data,8)
        for marker in [b'Ad privacy choices',b'reviewPrivacy',b'launchPrivacy',b'Contact and deletion',b'Checkout stopped']:
            with self.assertRaises(ValueError):
                validate(xml,'123456',data.replace(marker,b''),8)

    def test_internal_13(self):
        xml=XML.replace('versionCode="2"', 'versionCode="13"')
        data=(b'Signed in QA test card only 1 test ticket Do not repurchase permitted Reward saved Checkout stopped '
              b'Ad privacy choices reviewPrivacy launchPrivacy Contact and deletion')
        validate(xml,'123456',data,13)
        for marker in (b'QA test card only', b'launchPrivacy', b'permitted', b'Reward saved', b'Do not repurchase'):
            with self.assertRaises(ValueError):
                validate(xml,'123456',data.replace(marker,b''),13)
        with self.assertRaises(ValueError):
            validate(xml.replace('<application>', '<uses-permission android:name="com.google.android.gms.permission.AD_ID"/><application>'),
                     '123456',data,13)

    def test_internal_14(self):
        xml=XML.replace('versionCode="2"', 'versionCode="14"')
        data=(b'Signed in QA test card only 1 test ticket Do not repurchase permitted Reward saved Checkout stopped '
              b'Ad privacy choices reviewPrivacy launchPrivacy Contact and deletion Funds held')
        validate(xml,'123456',data,14)
        for marker in (b'Funds held', b'QA test card only', b'launchPrivacy', b'permitted', b'Reward saved', b'Do not repurchase'):
            with self.assertRaises(ValueError):
                validate(xml,'123456',data.replace(marker,b''),14)
        with self.assertRaises(ValueError):
            validate(xml.replace('<application>', '<uses-permission android:name="com.google.android.gms.permission.AD_ID"/><application>'),
                     '123456',data,14)

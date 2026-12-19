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

    def test_guest(self):
        with self.assertRaises(ValueError):
            validate(XML, '123456', b'Play Games not configured')

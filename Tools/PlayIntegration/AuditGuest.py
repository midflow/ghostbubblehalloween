"""Separate audit. The offline build still uses AuditAndroid.py unchanged."""
from pathlib import Path
import re,sys,subprocess,zipfile
apk,tools,host=map(Path,sys.argv[1:])
def dump(kind,*args):
    return subprocess.check_output([tools/'aapt','dump',kind,apk,*args],text=True)
info=dump('badging')
manifest=dump('xmltree','AndroidManifest.xml')
package='com.midflow.ghostbubblehalloween'
def check(ok,desc):
    if not ok: raise ValueError(desc)
    print(desc)
check("package: name='"+package+"'" in info and "targetSdkVersion:'36'" in info,'identity and API 36')
permissions=set(re.findall(r"uses-permission[^:]*: name='([^']+)'",info))
check(permissions=={'android.permission.INTERNET','android.permission.ACCESS_NETWORK_STATE',
      'android.permission.VIBRATE','com.android.vending.BILLING','android.permission.WAKE_LOCK',
      'android.permission.FOREGROUND_SERVICE',package+'.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION'},str(sorted(permissions)))
check('ca-app-pub-3940256099942544~3347511713' in manifest,'Google sample application only')
with zipfile.ZipFile(apk) as archive:
    check(any(b'Lcom/midflow/qa/GuestAds;' in archive.read(path) for path in archive.namelist()
              if path.endswith('.dex')), 'sample bridge in DEX')
check('PlayGamesInitProvider' not in manifest and 'games.APP_ID' not in manifest,'guest excludes auto init and app ID')
check('GamesResolutionActivity' in manifest and 'ProxyBillingActivity' in manifest and '9.0.0' in manifest,'Games and Billing 9 manifest')
check("native-code: 'arm64-v8a'" in info,'ARM64')
subprocess.run([tools/'zipalign','-c','-P','16','4',apk],check=True)
print('ZIP alignment 16 KiB')
graph=(host/'graph.txt').read_text()
for module in ('play-services-ads:25.6.0','play-services-games-v2:22.1.0','play-services-nearby:18.5.0','billingclient:billing:9.0.0'):
    check(module in graph and 'FAILED' not in graph,module)

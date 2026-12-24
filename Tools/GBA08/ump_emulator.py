"""Run only on a disposable GBA08 QA export and a disposable emulator.

Build the QA APK first. This private probe reuses the configured UMP app ID,
never the ad units. Do not ship its APK or install on a physical device.
"""
import argparse
import os
from pathlib import Path
import re
import subprocess

from internal_manifest import SAMPLE, app_id


def debug_java(java, region):
    marker = 'new ConsentRequestParameters.Builder().build()'
    if java.count(marker)!=2 or java.count('TEST+"')!=3 or SAMPLE.split('~')[0] not in java:
        raise ValueError('Unexpected demo bridge')
    if region not in ('EEA','REGULATED_US_STATE'):
        raise ValueError('Unsupported geography')
    return java.replace(marker, '''new ConsentRequestParameters.Builder()
        .setConsentDebugSettings(new ConsentDebugSettings.Builder(a)
            .setDebugGeography(ConsentDebugSettings.DebugGeography.DEBUG_GEOGRAPHY_'''+region+''')
            .build()).build()''')


def run(root,sdk,serial,region):
    if not re.fullmatch('emulator-[0-9]+',serial):
        raise ValueError('Emulator only')
    adb=[str(Path(os.environ['ANDROID_HOME'])/'platform-tools/adb'),'-s',serial]
    def shell(*args):
        return subprocess.check_output(adb+['shell',*args],text=True).strip()
    if shell('getprop','ro.kernel.qemu')!='1' or shell('getprop','sys.boot_completed')!='1':
        raise ValueError('Boot a disposable emulator')
    package='com.midflow.ghostbubble.qa'
    if shell('pm','list','packages',package):
        raise ValueError('Use a fresh emulator without saved preferences')
    if root.resolve()!=root or root.name!='probe' or Path('Builds').resolve() not in root.parents:
        raise ValueError('Expected disposable QA export')
    if 'applicationId "'+package+'"' not in (root/'launcher/build.gradle').read_text():
        raise ValueError('Not QA')
    lib=root/'unityLibrary/GooglePlayGamesManifest.androidlib'
    manifest=lib/'AndroidManifest.xml'
    source=lib/'src/main/java/com/midflow/qa/GuestAds.java'
    xml,java=manifest.read_text(),source.read_text()
    if xml.count(SAMPLE)!=1 or 'com.google.android.gms.games.APP_ID' in xml:
        raise ValueError('Not guest')
    jdk=Path(os.environ['JAVA_HOME'])
    gradle=jdk.parent/'Tools/gradle/lib/gradle-launcher-9.3.1.jar'
    try:
        source.write_text(debug_java(java,region))
        manifest.write_text(xml.replace(SAMPLE,app_id(sdk)))
        subprocess.run([jdk/'bin/java','-cp',gradle,'org.gradle.launcher.GradleMain',
                        '--offline','--no-daemon','--max-workers=3',':launcher:assembleRelease'],cwd=root,check=True)
        apk=root/'launcher/build/outputs/apk/release/launcher-release.apk'
        subprocess.run(adb+['install',apk],check=True)
    finally:
        source.write_text(java)
        manifest.write_text(xml)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('root',type=Path)
    parser.add_argument('sdk',type=Path)
    parser.add_argument('serial')
    parser.add_argument('region',choices=['EEA','REGULATED_US_STATE'])
    run(**vars(parser.parse_args()))

"""Build the Android-only negative control for Unity overhead, never install or publish."""
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

HERE = Path(__file__).resolve().parent
SRC = HERE.parents[1] / 'PlayIntegration'
PACKAGE = 'com.midflow.ghostbubble.adprobe'
SAMPLE = 'ca-app-pub-3940256099942544'
ANDROID = '{http://schemas.android.com/apk/res/android}'


def stage(root):
    if root.resolve() != root or (HERE.parents[2] / 'Builds') not in root.parents:
        raise ValueError('Use a fresh absolute project Builds directory')
    bridge = (SRC / 'GuestAds.java').read_text()
    if (set(re.findall(r'ca-app-pub-[0-9]+/', bridge)) != {SAMPLE+'/'} or
            sorted(re.findall(r'TEST\+"(\d+)"', bridge)) != ['1033173712','5224354917','6300978111']):
        raise ValueError('Check the sample ad template')
    doc = ET.parse(SRC/'GuestManifest.xml')
    ET.register_namespace('android', ANDROID[1:-1])
    tools = 'http://schemas.android.com/tools'
    ET.register_namespace('tools', tools)
    ET.SubElement(doc.getroot(), 'uses-permission', {
        ANDROID+'name':'com.google.android.gms.permission.AD_ID',
        '{'+tools+'}node':'remove'})
    app = doc.find('application')
    if [x.get(ANDROID+'value') for x in app.findall('meta-data')] != [SAMPLE+'~3347511713','true']:
        raise ValueError('Check Guest manifest')
    app.remove(app.find('activity'))
    app.set(ANDROID+'label','GB Ad Probe')
    app.set(ANDROID+'allowBackup','false')
    app.set(ANDROID+'theme','@android:style/Theme.Material.NoActionBar.Fullscreen')
    activity = ET.SubElement(app,'activity')
    for key,value in [('name','com.midflow.qa.Probe'),('screenOrientation','portrait'),('exported','true')]:
        activity.set(ANDROID+key,value)
    deps = (SRC/'Guest.gradle').read_text().split('dependencies {',1)[1]
    root.mkdir()
    src = root/'src/main/java/com/midflow/qa'
    src.mkdir(parents=True)
    shutil.copyfile(HERE/'Probe.java',src/'Probe.java')
    (src/'GuestAds.java').write_text(bridge)
    doc.write(root/'src/main/AndroidManifest.xml')
    # Match the game bridge. AndroidX Startup constructs the Room database by reflection.
    rules = (HERE.parent/'guest-rules.pro').read_text()
    (root/'probe.pro').write_text(rules+'\n-keep class androidx.work.impl.WorkDatabase* { *; }\n')
    (root/'settings.gradle').write_text("""
pluginManagement { repositories { gradlePluginPortal(); google(); mavenCentral() } }
dependencyResolutionManagement { repositories { google(); mavenCentral() } }
rootProject.name='GBAdProbe'
""")
    (root/'gradle.properties').write_text('android.useAndroidX=true\norg.gradle.jvmargs=-Xmx2048m\n')
    (root/'build.gradle').write_text("""
plugins { id 'com.android.application' version '9.1.1' }
android {
    namespace 'com.midflow.qa'
    compileSdk 36
    defaultConfig {
        applicationId '""" + PACKAGE + """'
        minSdk 25
        targetSdk 36
        versionCode 1
        versionName 'probe'
    }
    buildTypes {
        release {
            signingConfig signingConfigs.debug
            minifyEnabled true
            proguardFiles getDefaultProguardFile('proguard-android-optimize.txt'), 'probe.pro'
        }
    }
}
dependencies {""" + deps)


if __name__=='__main__':
    project = Path(sys.argv[1])
    stage(project)
    jdk = Path(os.environ['JAVA_HOME'])
    gradle = jdk.parent/'Tools/gradle/lib/gradle-launcher-9.3.1.jar'
    subprocess.run([jdk/'bin/java','-cp',gradle,'org.gradle.launcher.GradleMain',
                    '--offline','--no-daemon','--max-workers=3','assembleRelease'],cwd=project,check=True)
    apk, = (project/'build/outputs/apk/release').glob('*.apk')
    tools = Path(os.environ['ANDROID_HOME'])/'build-tools/36.0.0'
    subprocess.run([tools/'apksigner','verify',apk],check=True)
    info = subprocess.check_output([tools/'aapt','dump','badging',apk],text=True)
    if not info.startswith("package: name='"+PACKAGE+"'"):
        raise ValueError('Unexpected package')
    print(info.splitlines()[0])

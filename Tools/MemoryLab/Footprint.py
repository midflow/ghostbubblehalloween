"""Create a new, disposable Gradle experiment from an audited Development Guest."""
import argparse
from pathlib import Path
import shutil
from xml.etree import ElementTree as ET

ANDROID = '{http://schemas.android.com/apk/res/android}'
TOOLS = '{http://schemas.android.com/tools}'
APP = 'com.midflow.qa.GuestApplication'
BLOCKS = {'main': 4, 'thread': 4, 'gfx-main': 4, 'gfx-thread': 4,
          'profiler': 4, 'cache': 2, 'typetree': 1}


def allocator(text):
    for name, size in BLOCKS.items():
        key = 'memorysetup-' + name + '-allocator-block-size'
        if key + '=' in text:
            raise ValueError('existing override: ' + key)
        text = text.rstrip() + f'\n{key}={size * 1048576}\n'
    return text


def defer(manifest):
    root = ET.fromstring(manifest)
    app = root.find('application')
    if app is None or ANDROID+'name' in app.attrib:
        raise ValueError('unexpected Application')
    app.set(ANDROID+'name', APP)
    provider = ET.SubElement(app, 'provider', {
        ANDROID+'name': 'androidx.startup.InitializationProvider',
        ANDROID+'authorities': '${applicationId}.androidx-startup',
        TOOLS+'node': 'merge'})
    ET.SubElement(provider, 'meta-data', {
        ANDROID+'name': 'androidx.work.WorkManagerInitializer', TOOLS+'node': 'remove'})
    ET.register_namespace('android', ANDROID[1:-1])
    ET.register_namespace('tools', TOOLS[1:-1])
    return ET.tostring(root, encoding='utf-8', xml_declaration=True)


def shrink_debug(text):
    key = 'debug {\n            minifyEnabled false'
    if text.count(key) != 1:
        raise ValueError('unexpected debug build type')
    return text.replace(key, """debug {
            minifyEnabled true
            proguardFiles 'guest-rules.pro'""")


def stage(host, dest, native, lazy, shrink=False):
    base = Path('Builds').resolve()
    if base not in host.parents or base not in dest.parents or host in dest.parents or dest.exists():
        raise ValueError('use separate disposable hosts inside Builds')
    gradle = host/'Library/Bee/Android/Prj/IL2CPP/Gradle'
    lib = Path('unityLibrary/GooglePlayGamesManifest.androidlib')
    boot = Path('unityLibrary/src/main/assets/bin/Data/boot.config')
    if (gradle/lib/'build.gradle').read_bytes() != Path('Tools/PlayIntegration/Guest.gradle').read_bytes():
        raise ValueError('expected Guest SDK host')
    if 'player-connection-mode=Listen' not in (gradle/boot).read_text():
        raise ValueError('expected Development player')
    # With no switches this is the matching clean Gradle repack control.
    shutil.copytree(gradle, dest, ignore=shutil.ignore_patterns('build', '.gradle'))
    if shrink:
        launcher = dest/'launcher/build.gradle'
        launcher.write_text(shrink_debug(launcher.read_text()))
        shutil.copyfile(Path(__file__).with_name('guest-rules.pro'), launcher.parent/'guest-rules.pro')
    if native:
        (dest/boot).write_text(allocator((dest/boot).read_text()))
    if lazy:
        manifest = dest/'launcher/src/main/AndroidManifest.xml'
        manifest.write_bytes(defer(manifest.read_bytes()))
        shutil.copyfile(Path(__file__).with_name('GuestApplication.java'),
                        dest/lib/'src/main/java/com/midflow/qa/GuestApplication.java')
        with (dest/lib/'build.gradle').open('a') as stream:
            stream.write("\ndependencies { implementation 'androidx.work:work-runtime:2.7.0' }\n")


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('host', type=Path)
    parser.add_argument('dest', type=Path)
    parser.add_argument('--native', action='store_true')
    parser.add_argument('--lazy', action='store_true')
    parser.add_argument('--shrink', action='store_true')
    args = parser.parse_args()
    stage(args.host.resolve(), args.dest.resolve(), args.native, args.lazy, args.shrink)

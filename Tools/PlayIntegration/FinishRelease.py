"""Finish an isolated Unity ReleaseExport without passing credentials to Gradle."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'MemoryLab'))
from Footprint import allocator


def prepare(root,variant):
    launcher=root/'launcher/build.gradle'
    boot=root/'unityLibrary/src/main/assets/bin/Data/boot.config'
    text=launcher.read_text()
    side=os.environ.get("GB_QA05")=="1"
    package="com.midflow.ghostbubble.qa" if side else "com.midflow.ghostbubble"
    if side and (variant!="probe" or "versionCode 12" not in text):
        raise ValueError("Expected guest-only QA 12")
    if f'applicationId "{package}"' not in text or 'versionName "2.0.0"' not in text:
        raise ValueError('wrong package or version')
    start='        release {\n            minifyEnabled true\n'
    signature='            signingConfig signingConfigs.debug'
    if text.count(start)!=1 or 'guest-rules.pro' in text or 'player-connection-mode' in boot.read_text():
        raise ValueError('expected pristine Release export with R8')
    prefix,release=text.split(start)
    if release.count(signature)!=1:
        raise ValueError('unexpected signing configuration')
    if variant=='upload':
        release=release.replace(signature,'')
    rules=Path(__file__).resolve().parents[1]/'MemoryLab/guest-rules.pro'
    boot.write_text(allocator(boot.read_text()))
    shutil.copyfile(rules,launcher.parent/rules.name)
    launcher.write_text(prefix+start+"            proguardFiles 'guest-rules.pro'\n"+release)


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('root',type=Path)
    parser.add_argument('variant',choices=['probe','upload'])
    args=parser.parse_args()
    root=args.root.resolve()
    if root.name!=args.variant or Path('Builds').resolve() not in root.parents:
        parser.error('use an isolated Builds export named for the variant')
    prepare(root,args.variant)
    java=Path(os.environ['JAVA_HOME'])
    gradle=java.parent/'Tools/gradle/lib/gradle-launcher-9.3.1.jar'
    task='assembleRelease' if args.variant=='probe' else 'bundleRelease'
    with (root/'graph.txt').open('x') as log:
        subprocess.run([java/'bin/java','-classpath',gradle,'org.gradle.launcher.GradleMain',
                        '--offline','--no-daemon','--max-workers=3',':launcher:'+task,
                        ':launcher:dependencies','--configuration','releaseRuntimeClasspath'],
                       cwd=root,stdout=log,stderr=subprocess.STDOUT,check=True)

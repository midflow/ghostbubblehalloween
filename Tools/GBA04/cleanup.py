"""Dry run unless --apply is given. Only disposable export copies from this run."""
import argparse,hashlib,os,shutil,zipfile
from pathlib import Path
root=Path(__file__).resolve().parents[2]
base=root/'Builds/G04'
def check(ok,msg):
    if not ok: raise ValueError(msg)
def validate(archive):
    check(archive.parent==base and archive.match('GhostBubbleAdventure_GBA04_QA_*.zip') and not archive.is_symlink(),archive)
    with zipfile.ZipFile(archive) as z:
        check(z.testzip() is None,'CRC')
        hashes={line[66:]:line[:64] for line in z.read('SHA256SUMS.txt').decode().splitlines()}
        check(len(hashes)+1==len(z.namelist()) and set(z.namelist())==set(hashes)|{'SHA256SUMS.txt'},'inventory')
        for name,digest in hashes.items():
            check(hashlib.sha256(z.read(name)).hexdigest()==digest,name)
        apk='GhostBubbleAdventure_QA.apk'
        check(hashes['01_ANDROID/'+apk]==hashlib.sha256((base/apk).read_bytes()).hexdigest(),'APK')
        check('02_VISUAL_REVIEW/OWNER_REVIEW.html' in hashes,'review')
def targets():
    check(base.resolve()==base and not (root/'Builds').is_symlink() and not base.is_symlink(),base)
    for stage in ('iteration1','iteration2','iteration3','iteration4'):
        for item in ('upload','game.apks','GhostBubbleAdventure_QA.apk'):
            if item=='GhostBubbleAdventure_QA.apk' and stage=='iteration4': continue
            path=base/stage/item
            check(not path.parent.is_symlink() and not path.is_symlink(),path)
            if not path.exists(): continue
            check((path.parent/'GhostBubbleAdventure_QA.apk').is_file(),stage)
            if item=='upload': check((path/'graph.txt').is_file() and (path/'unityLibrary').is_dir(),path)
            if item.endswith('.apk'):
                check(path.is_file() and (path.parent/'verify.log').is_file() and zipfile.is_zipfile(path),path)
            size=0
            for p in [path,*path.rglob('*')]:
                check(not p.is_symlink() and p.name.lower() not in ('.git','credentials','backup','saves') and p.suffix.lower() not in ('.jks','.keystore','.p12','.pem','.key','.cer','.pfx'),p)
                if p.is_file(): size+=p.stat().st_size
            print(path.relative_to(root),size)
            yield path
if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--apply',type=Path,metavar='VERIFIED_ZIP')
    args=parser.parse_args()
    files=list(targets())
    if args.apply:
        validate(args.apply.absolute())
        before=shutil.disk_usage(base).free
        for p in files:
            if p.is_dir(): shutil.rmtree(p)
            else: p.unlink()
        print('free bytes',before,shutil.disk_usage(base).free)

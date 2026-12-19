"""Validate the entire archive and the exact tested APK before handing off."""
import hashlib,json,sys,zipfile
from pathlib import Path

def verify(path,apk,guest=None,bundle=None):
    with zipfile.ZipFile(path) as archive:
        def check(ok,msg):
            if not ok: raise ValueError(msg)
        names=archive.namelist()
        check(len(names)==len(set(names)) and archive.testzip() is None,'duplicate or corrupt member')
        check(all(not Path(n).is_absolute() and '..' not in Path(n).parts for n in names),'unsafe path')
        index=json.loads(archive.read('ARTIFACTS.json'))
        sums=archive.read('SHA256SUMS.txt').decode().splitlines()
        checks={s[66:]:s[:64] for s in sums}
        check(len(sums)==len(checks) and set(checks)==set(names)-{'SHA256SUMS.txt'},'checksum inventory')
        files={f['path']:f for f in index['files']}
        check(len(files)==len(index['files']) and set(files)==set(checks)-{'ARTIFACTS.json'},'manifest')
        for name,digest in checks.items():
            data=archive.read(name)
            check(hashlib.sha256(data).hexdigest()==digest,name)
            if name in files:
                check(files[name]['bytes']==len(data) and files[name]['sha256']==digest,name)
        builds=[s for s in names if s.lower().endswith('.apk')]
        if 'external_apk' in index:
            check(guest is None,'unexpected extra APK')
            actual=hashlib.sha256(apk.read_bytes()).hexdigest()
            check(not builds and index['external_apk']==dict(path=apk.name,bytes=apk.stat().st_size,
                  sha256=actual,source=index['runtime']) and apk.stem==path.stem,'external APK mismatch')
        else:
            if guest:
                check(len(builds)==2 and 'build/guest.apk' in builds and
                      archive.read('build/guest.apk')==guest.read_bytes(),'Guest APK mismatch')
                builds.remove('build/guest.apk')
            check(len(builds)==1 and builds[0].startswith('build/') and archive.read(builds[0])==apk.read_bytes(),'APK mismatch')
        if bundle:
            check([n for n in names if n.lower().endswith('.aab')]==['build/internal.aab'] and
                  archive.read('build/internal.aab')==bundle.read_bytes(),'AAB mismatch')
        if guest:
            for name in ('build/guest.apk','build/qa.apk','build/internal.aab'):
                check(files[name]['source']==index['runtime'],'build provenance')
        print(index['runtime'],index['head'],len(names),'entries',len(checks),'hashes',sum(n.endswith('.mp4') for n in names),'videos')
        print(apk.name,apk.stat().st_size,hashlib.sha256(apk.read_bytes()).hexdigest())
    print(path,path.stat().st_size,hashlib.sha256(path.read_bytes()).hexdigest())

if __name__=='__main__':
    if len(sys.argv) not in (3,5):
        raise SystemExit('archive offline_apk [guest_apk internal_aab]')
    verify(*map(Path,sys.argv[1:]))

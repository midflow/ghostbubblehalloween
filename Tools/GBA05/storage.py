"""Rotate only verified project-local QA artifacts, never traverse build trees."""
import argparse,hashlib,json,os,shutil,zipfile,fcntl,subprocess
from pathlib import Path

def require(ok,msg):
    if not ok: raise ValueError(str(msg))

def digest(path):
    h=hashlib.sha256()
    with path.open('rb') as f:
        for block in iter(lambda:f.read(1024*1024),b''):h.update(block)
    return h.hexdigest()

def verify(path):
    with zipfile.ZipFile(path) as z:
        names=z.namelist()
        require(z.testzip() is None and len(set(names))==len(names),'CRC or duplicate')
        expected={r[66:]:r[:64] for r in z.read('SHA256SUMS.txt').decode().splitlines()}
        require(set(names)==set(expected)|{'SHA256SUMS.txt'},'coverage')
        for k,h in expected.items():
            require('..' not in Path(k).parts and not k.startswith('/') and hashlib.sha256(z.read(k)).hexdigest()==h,k)
        return expected

def main():
    p=argparse.ArgumentParser()
    p.add_argument('root',type=Path)
    p.add_argument('archive',type=Path)
    p.add_argument('--apply',action='store_true')
    args=p.parse_args()
    root=args.root.absolute()
    require(root==root.resolve()==Path(__file__).resolve().parents[2],root)
    base=root/'Builds/G05'
    archive=args.archive.absolute()
    require(archive.parent==base and archive.name.startswith('GhostBubbleAdventure_GBA05_QA_') and archive.suffix=='.zip',archive)
    def safe(file):
        require(file.is_file() and file.resolve()==file and not file.is_symlink() and file.stat().st_nlink==1,file)
    safe(archive)
    lockpath=base/'rotation.lock'
    require(not lockpath.is_symlink() and lockpath.resolve()==lockpath,lockpath)
    with lockpath.open('a') as lock:
        fcntl.flock(lock,fcntl.LOCK_EX|fcntl.LOCK_NB)
        data=verify(archive)
        apk=base/'clean/Builds/G05/GhostBubbleQA.apk'
        safe(apk)
        require(data['01_ANDROID/GhostBubbleQA.apk']==digest(apk),'APK')
        prev=root/'Builds/G04/GhostBubbleAdventure_GBA04_QA_b1ad2b5d_20261222-0635.zip'
        safe(prev)
        keep=verify(prev)
        require(keep['01_ANDROID/GhostBubbleAdventure_QA.apk']==digest(root/'Builds/G04/GhostBubbleAdventure_QA.apk'),'rollback')
        old=root/'Builds/G04/GhostBubbleAdventure_GBA04_QA_2cb39e6e_20261222-0615.zip'
        targets=[]
        if old.exists() or old.is_symlink():
            safe(old)
            require(digest(old)=='d36c914455571fce6d876f783955b3657bf901246303c4dc24033685009db68f',old)
            prior=verify(old)
            require(prior['01_ANDROID/GhostBubbleAdventure_QA.apk']==digest(root/'Builds/G04/iteration4/GhostBubbleAdventure_QA.apk'),'older APK')
            require(all(data.get(k)==v for k,v in prior.items() if k.startswith('05_ARTWORK/restore/') or k.endswith('Unified_v1.0.zip')),'retain inputs')
            targets.append(old)
        for name in ['05_ARTWORK/GhostBubbleAdventure_GBA_ART_03_Unified_v1.0.zip']:
            f=base/'input'/name
            if f.exists() or f.is_symlink():
                safe(f)
                require(data[name]==digest(f)==keep[name],'art copy')
                targets.append(f)
        plan=[]
        for path in targets:
            result=subprocess.run(['/usr/sbin/lsof','-t',str(path)],capture_output=True)
            require(result.returncode==1 and not result.stdout and not result.stderr,'busy or unknown')
            plan.append(dict(path=str(path.relative_to(root)),sha256=digest(path),bytes=path.stat().st_size))
        def footprint(folder):
            require(folder.is_dir() and folder.resolve()==folder,folder)
            result=subprocess.run(['/usr/sbin/lsof','-t','+D',str(folder)],capture_output=True)
            require(result.returncode==1 and not result.stdout and not result.stderr,'export in use or unknown')
            total=0
            signature=hashlib.sha256()
            for member in sorted(folder.rglob('*')):
                require(not member.is_symlink() and member.resolve()==member,member)
                require(member.suffix.lower() not in ('.pem','.key','.jks','.keystore','.p12','.pfx','.cer') and
                        member.name.lower() not in ('.git','backup','saves','credentials','playerprefs'),member)
                if member.is_dir():continue
                safe(member)
                total+=member.stat().st_size
                signature.update(str(member.relative_to(folder)).encode()+digest(member).encode())
            return dict(path=str(folder.relative_to(root)),sha256=signature.hexdigest(),bytes=total)
        exports=[]
        for group in ('first','second'):
            export=base/group/'probe'
            if not export.exists() and not export.is_symlink():continue
            require((export/'graph.txt').is_file() and (export/'unityLibrary').is_dir(),export)
            require(digest(export/'launcher/build/outputs/apk/release/launcher-release.apk')==digest(base/group/'GhostBubbleQA.apk'),'QA export')
            exports.append(export)
            plan.append(footprint(export))
        manifest=base/'preview.json'
        for path in (manifest,root/'qa/storage_cleanup_manifest.json'):
            require(path.resolve()==path and not path.is_symlink(),path)
        if args.apply:
            require(json.loads(manifest.read_text())==plan,'preview first')
            before=shutil.disk_usage(root).free
            for f,entry in zip(targets,plan):
                safe(f)
                require(digest(f)==entry['sha256'],f)
                f.unlink()
            for export,entry in zip(exports,plan[len(targets):]):
                require(footprint(export)==entry,'export changed')
                shutil.rmtree(export)
            after=shutil.disk_usage(root).free
            result=dict(removed=plan,before=before,after=after,net=after-before,logical=sum(x['bytes'] for x in plan))
            (root/'qa/storage_cleanup_manifest.json').write_text(json.dumps(result,indent=2)+'\n')
            print(result)
        else:
            print(plan)
            manifest.write_text(json.dumps(plan))
if __name__=='__main__': main()

"""Offline import transaction. Run with Unity closed on a disposable host."""
from art import *

def inventory(root):
    check(root.resolve()==root.absolute() and not root.is_symlink(),root)
    result={}
    if root.exists():
        for path in root.rglob('*'):
            check(not path.is_symlink(),path)
            if path.is_file():
                result[path.relative_to(root).as_posix()]=sha(path.read_bytes())
    return result

def manifest(folder):
    return {p.name:sha(p.read_bytes()) for p in folder.glob('*.png')}

def execute(action,package,root,chosen=None,previous=None):
    root=root.absolute()
    check(root.resolve()==root and root.name=='Resources' and root.parent.name=='SweetHalloween',root)
    target=root/'Seasons'
    old=inventory(target)
    if action=='rollback':
        check(previous and previous.absolute().parent==root.parents[2]/'SeasonTransactions' and previous.is_dir() and previous.resolve()==previous.absolute(),previous)
        state=json.loads((previous/'transaction.json').read_text())
        check(state['root']==str(target) and state['after']==old and state['before']==inventory(previous/'before'),'modified since import')
        check(not (previous/'reverted').exists(),'already reverted')
        target.rename(previous/'reverted')
        try:
            if state['before']:(previous/'before').rename(target)
        except Exception:
            (previous/'reverted').rename(target)
            raise
        return {'restored':len(state['before'])}
    with zipfile.ZipFile(package) as z:
        groups=validate(z)
        ids=[canonical(chosen)] if chosen else sorted(groups)
        report={'sha256':sha(package.read_bytes()),'themes':{},'action':action}
        for id in ids:
            check(id in groups,id)
            before=manifest(target/id)
            files={slot.replace('.','_')+'.png':sha(z.read(row['path'])) for slot,row in groups[id].items()}
            report['themes'][id]={'count':len(files),'changed':[k for k,v in files.items() if before.get(k)!=v],
                                  'removed':sorted(before.keys()-files.keys()),
                                  'estimatedASTCBytes':sum(((a['width']+n-1)//n)*((a['height']+n-1)//n)*16 for a in groups[id].values() for n in [6 if a['slot']=='stage' else 4])}
        if action in ('validate','dry-run','compare'):return report
        check(action in ('stage','import'),'action')
        work=root.parents[2]/'SeasonTransactions'
        check(work.resolve()==work and root.parents[1].name=='Assets',work)
        work.mkdir(exist_ok=True)
        tx=Path(tempfile.mkdtemp(dir=work))
        staged=tx/'staged'
        if target.exists():shutil.copytree(target,staged)
        else:staged.mkdir()
        for id in ids:
            folder=staged/id
            if folder.exists():
                check((folder/'skin.json').exists(),'unmanaged directory')
                folder.rename(tx/('old-'+id))
            folder.mkdir()
            folder_meta=staged/(id+'.meta')
            if not folder_meta.exists():folder_meta.write_text('fileFormatVersion: 2\nguid: '+sha(('GBA06/dir/'+id).encode())[:32]+'\nfolderAsset: yes\n')
            p=profile(id)
            for slot,a in sorted(groups[id].items()):
                write(folder,p,a,z.read(a['path']),root/'GlossyV02/bubble_blue_moon.png.meta')
                filename=slot.replace('.','_')+'.png.meta'
                current=target/id/filename
                if current.exists():
                    meta=yaml.safe_load((folder/filename).read_text())
                    meta['guid']=yaml.safe_load(current.read_text())['guid']
                    (folder/filename).write_text(yaml.safe_dump(meta,sort_keys=False))
            (folder/'skin.json').write_text(json.dumps(p,indent=2))
            meta=target/id/'skin.json.meta'
            if meta.exists():shutil.copyfile(meta,folder/meta.name)
            else:(folder/'skin.json.meta').write_text('fileFormatVersion: 2\nguid: '+sha(('GBA06/skin/'+id).encode())[:32]+'\n')
        report['transaction']=str(tx)
        (tx/'transaction.json').write_text(json.dumps(dict(root=str(target),before=old,after=inventory(staged))))
        if action=='import':
            check(inventory(target)==old,'concurrent change')
            if target.exists():target.rename(tx/'before')
            try:staged.rename(target)
            except Exception:
                if (tx/'before').exists():(tx/'before').rename(target)
                raise
        return report

if __name__=='__main__':
    cli=argparse.ArgumentParser()
    cli.add_argument('action',choices=['validate','dry-run','stage','compare','import','rollback'])
    cli.add_argument('--package',type=Path)
    cli.add_argument('--root',type=Path,default=Path('Builds/G04/sdk/Assets/SweetHalloween/Resources'))
    cli.add_argument('--theme')
    cli.add_argument('--previous',type=Path)
    args=cli.parse_args()
    print(json.dumps(execute(args.action,args.package,args.root,args.theme,args.previous),indent=2))

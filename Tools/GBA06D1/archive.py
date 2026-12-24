"""Build and verify a private QA tree. Refuse unsafe paths or incomplete local references."""
from pathlib import Path
from html.parser import HTMLParser
import hashlib,json,zipfile,tempfile,sys,re,stat
from urllib.parse import urlparse

def need(ok,message):
    if not ok:raise ValueError(message)

def digest(b):return hashlib.sha256(b).hexdigest()
class Offline(HTMLParser):
    def __init__(self):
        super().__init__()
        self.ids=set()
        self.refs=set()
    def handle_starttag(self,tag,attrs):
        for k,v in attrs:
            if k=='id':self.ids.add(v)
            if k in ('href','src','poster'):self.refs.add(v)
    def validate(self,root):
        self.feed((root/'OWNER_REVIEW.html').read_text())
        self.close()
        for path in self.refs:
            if path.startswith('#'):need(path[1:] in self.ids,path)
            else:
                p=root/path
                need(not urlparse(path).scheme and p.resolve().is_relative_to(root.resolve()) and p.is_file(),path)
        return len(self.refs)

def package(source,out):
    need(source.is_dir() and not source.is_symlink() and out.parent.resolve()!=source.resolve(),'paths')
    hashes={}
    with zipfile.ZipFile(out,'x',zipfile.ZIP_DEFLATED,compresslevel=4) as z:
        for p in sorted(source.rglob('*')):
            need(not p.is_symlink(),p)
            if p.is_dir():continue
            n=p.relative_to(source).as_posix()
            need(not re.search(r'(?i)(\.aab|\.key|\.zip|\.pem|\.keystore|\.jks|\.p12|google-services\.json|credentials\.json|\.DS_Store)$',n),n)
            need(n!='SHA256SUMS.txt',n)
            buf=p.read_bytes()
            if p.suffix in ('.txt','.log','.json','.md','.html','.csv'):
                for marker in (b'/Users/',b'PRIVATE KEY',b'@gmail.com',b'Bearer ',b'password='):
                    need(marker not in buf,n)
            hashes[n]=digest(buf)
            z.writestr(n,buf)
        z.writestr('SHA256SUMS.txt',''.join(f'{h}  {n}\n' for n,h in hashes.items()))
    return verify(out)

def verify(out):
    with tempfile.TemporaryDirectory(dir=out.parent) as temp,zipfile.ZipFile(out) as z:
        names=z.namelist()
        need(len({n.casefold() for n in names})==len(names) and len(names)<2000,'entries')
        for f in z.infolist():
            need('..' not in Path(f.filename).parts and not f.filename.startswith('/') and
                 '\\' not in f.filename and not stat.S_ISLNK(f.external_attr>>16),f.filename)
        need(sum(f.file_size for f in z.infolist())<1024**3,'expanded size')
        need(z.testzip() is None,'CRC')
        z.extractall(temp)
        root=Path(temp)
        hashes={l[66:]:l[:64] for l in (root/'SHA256SUMS.txt').read_text().splitlines()}
        need(set(hashes)==set(names)-{'SHA256SUMS.txt'},'inventory')
        for n,h in hashes.items():need(digest((root/n).read_bytes())==h,n)
        links=Offline().validate(root)
        apk,=[n for n in names if n.endswith('.apk')]
        build=json.loads((root/'01_ANDROID/BUILD_INFO.json').read_text())
        need(hashes[apk]==build['sha256'] and (root/apk).stat().st_size==build['bytes'],'APK')
        return dict(payloads=len(hashes),links=links,bytes=out.stat().st_size,sha256=digest(out.read_bytes()))

if __name__=='__main__':
    print(json.dumps(verify(Path(sys.argv[1])) if len(sys.argv)==2 else package(Path(sys.argv[1]),Path(sys.argv[2]))))

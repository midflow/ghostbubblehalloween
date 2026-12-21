"""Prepare a private native symbols archive only for matching ARM64 Unity release binaries."""
import argparse
import re
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZipFile, ZIP_DEFLATED

ENGINE = Path.home()/'Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer'
READELF = ENGINE/'NDK/toolchains/llvm/prebuilt/darwin-x86_64/bin/llvm-readelf'


def build_id(path, symbols=False):
    data = subprocess.check_output([READELF,'-n','-S','-W',path],text=True)
    ids = set(re.findall(r'Build ID: ([0-9a-f]+)', data))
    if len(ids)!=1 or (symbols and '.symtab' not in data):
        raise ValueError('Missing unique build ID or symbol table for '+path.name)
    return ids.pop()


def collect(bundle):
    result = {}
    with TemporaryDirectory() as tmp, ZipFile(bundle) as archive:
        for entry in archive.namelist():
            if not entry.startswith('base/lib/') or not entry.endswith('.so'):
                continue
            name=Path(entry).name
            if entry!='base/lib/arm64-v8a/'+name or name not in ('libil2cpp.so','libunity.so','libmain.so'):
                raise ValueError('Unexpected native library')
            binary=Path(tmp)/name
            binary.write_bytes(archive.read(entry))
            expected=build_id(binary)
            if name=='libil2cpp.so':
                candidates=(bundle.parent/'unityLibrary/build').glob('il2cpp_arm64-v8a_Release/**/libil2cpp.sym.so')
            elif name=='libunity.so':
                candidates=(bundle.parent.parent/'sdk/Library/Bee/artifacts/Android/libunity/arm64-v8a').glob('libunity.sym.so')
            else:
                candidates=(ENGINE/'Variations/il2cpp').glob('Release*/Symbols/arm64-v8a/'+binary.stem+'.sym.so')
            matches=[path for path in candidates if build_id(path,True)==expected]
            if not matches:
                raise ValueError('No matching symbols for '+name)
            result['arm64-v8a/'+name]=matches[0]
            print(name,expected,'matched')
    if len(result)!=3:
        raise ValueError('Missing Unity libraries')
    return result


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('bundle',type=Path)
    parser.add_argument('output',type=Path)
    args=parser.parse_args()
    libraries=collect(args.bundle)
    with ZipFile(args.output,'x',ZIP_DEFLATED) as out:
        for name,path in libraries.items():
            out.write(path,name)
    with ZipFile(args.output) as out:
        if set(out.namelist())!=set(libraries) or out.testzip():
            raise ValueError('Invalid symbols archive')

"""Prepare two disposable Guest controls from a verified SDK integration host."""
import sys
import shutil
from pathlib import Path

def edit(p, old, new):
    data=p.read_bytes()
    if data.count(old.encode())!=1:
        raise ValueError(str(p))
    p.write_bytes(data.replace(old.encode(),new.encode()))

def stage(host, folder, dev):
    root=Path('Builds').resolve()
    if root not in host.parents or root not in folder.parents or host in folder.parents or folder in host.parents:
        raise ValueError('use separate temporary paths inside Builds')
    folder.mkdir()
    for name in ('Assets','Packages','ProjectSettings','docs'):
        ignore=None if dev else shutil.ignore_patterns('GlossyV02','GlossyV03','GlossyV04')
        shutil.copytree(host/name,folder/name,ignore=ignore)
    assets=folder/'Assets'
    if not dev and any(d for d in assets.rglob('GlossyV*') if d.is_dir()):
        raise ValueError('unexpected art')
    scripts=assets/'SweetHalloween/Scripts'
    guard='Assets/SweetHalloween/Editor/VillageImport.cs'
    if Path(guard).read_bytes()!=(folder/guard).read_bytes():
        raise ValueError('build guard mismatch')
    # Both players use the source-only presentation. Editor validation stays intact.
    edit(scripts/'GUI/VillageArt.cs','if (!cache.TryGetValue', '''#if !UNITY_EDITOR
        return null;
#else
        if (!cache.TryGetValue''')
    edit(scripts/'GUI/VillageArt.cs','return sprite;', 'return sprite;\n#endif')
    edit(scripts/'GUI/VillageScreen.cs','int cap = PlayerPrefs.GetInt("RenderWidth",0);','int cap = 720;')
    edit(scripts/'Bubbles/LevelData.cs','restoredSeed ?? Environment.TickCount','restoredSeed ?? 1729')
    edit(scripts/'Progression/Progress.cs','bool Isolated => Application.isBatchMode;', 'bool Isolated => true;')
    shutil.copyfile(Path(__file__).with_name('MemoryControl.cs'),assets/'MemoryControl.cs')

if __name__=='__main__':
    for name in ('rel','dev'):
        stage(Path(sys.argv[1]).resolve(),Path(sys.argv[2]).resolve()/name,name=='dev')

"""Native resolution controls, only on disposable staged hosts."""
from argparse import ArgumentParser
from pathlib import Path
import os
import subprocess
from ExtraControls import build


def tune(data):
    size = b'asyncUploadBufferSize: 16'
    retain = b'asyncUploadPersistentBuffer: 1'
    if not data.count(size) or data.count(size) != data.count(retain):
        raise ValueError('unexpected upload settings')
    return data.replace(size, b'asyncUploadBufferSize: 4').replace(
        retain, b'asyncUploadPersistentBuffer: 0')


def candidate(root, project):
    folder = (root/project).resolve()
    if (Path('Builds').resolve() not in root.parents or folder.parent != root or
            not (folder/'Assets/MemoryControl.cs').is_file()):
        raise ValueError('expected isolated MemoryLab host')
    quality = folder/'ProjectSettings/QualitySettings.asset'
    if folder not in quality.resolve().parents:
        raise ValueError('external settings')
    original = quality.read_bytes()
    try:
        quality.write_bytes(tune(original))
        if project == 'rel':
            build(root, project, 'compact', 'VillageScreen.cs',
                  lambda data: data.replace(b'int cap = 720;', b'int cap = 0;'), True)
        else:
            build(root, project, 'pretty', 'VillageArt.cs',
                  lambda _: Path('Assets/SweetHalloween/Scripts/GUI/VillageArt.cs').read_bytes(), True)
    finally:
        quality.write_bytes(original)


def guest(host):
    if host.parent != Path('Builds').resolve() or not host.name.startswith('PlayCheck.'):
        raise ValueError('expected isolated PlayIntegration host')
    for source, target in [('Tools/PlayIntegration/PlayBridge.cs', 'Assets/PlayBridge.cs'),
                           ('Tools/PlayIntegration/GuestBuild.cs', 'Assets/Editor/GuestBuild.cs'),
                           ('Assets/SweetHalloween/Editor/VillageImport.cs', None),
                           ('Assets/SweetHalloween/Scripts/GUI/VillageScreen.cs', None)]:
        if Path(source).read_bytes() != (host/(target or source)).read_bytes():
            raise ValueError('outdated Guest host: ' + source)
    settings = host/'ProjectSettings/QualitySettings.asset'
    editor = host/'Assets/Editor/Backend.cs'
    if (host/'Assets/MemoryControl.cs').exists() or editor.exists() or (host/'compact.apk').exists():
        raise ValueError('expected unused Guest output')
    if any(host not in p.resolve().parents for p in (settings, editor)):
        raise ValueError('external files')
    original = settings.read_bytes()
    try:
        settings.write_bytes(tune(original))
        editor.write_bytes(Path(__file__).with_name('Backend.cs').read_bytes())
        subprocess.run([os.environ['UNITY_EDITOR'], '-batchmode', '-quit', '-projectPath', str(host),
                        '-buildTarget', 'Android', '-executeMethod', 'Backend.Guest',
                        '-campaignApkOutput', str(host/'compact.apk'),
                        '-logFile', str(host/'compact.log')], check=True)
        if not (host/'compact.apk').is_file():
            raise ValueError('missing Guest APK')
    finally:
        settings.write_bytes(original)
        editor.unlink(missing_ok=True)


if __name__ == '__main__':
    parser = ArgumentParser(description=__doc__)
    parser.add_argument('root', type=Path)
    parser.add_argument('project', choices=('dev', 'rel', 'guest'))
    args = parser.parse_args()
    if args.project == 'guest':
        guest(args.root.resolve())
    else:
        candidate(args.root.resolve(), args.project)

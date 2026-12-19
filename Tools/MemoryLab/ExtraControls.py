"""Build two additional internal controls from a staged, idle MemoryLab pair.
Never change player project files. Restore the disposable scripts on exit.
"""
import os
import shutil
from pathlib import Path
import subprocess
import sys


def build(root, project, name, source, change, compact=False):
    folder=root/project
    if not (folder/'Assets/MemoryControl.cs').is_file():
        raise ValueError('expected staged memory control')
    destination=root/(name+'.apk')
    if destination.exists():
        raise FileExistsError(destination)
    path=folder/'Assets/SweetHalloween/Scripts/GUI'/source
    before=path.read_bytes()
    updated=change(before)
    if before==updated:
        raise ValueError('unexpected source')
    args=[os.environ['UNITY_EDITOR'],'-batchmode','-quit','-projectPath',str(folder),
          '-buildTarget','Android','-executeMethod','CampaignAndroidBuild.BuildQaApk',
          '-campaignApkOutput',str(destination),'-logFile',str(root/(name+'.log'))]
    if compact:
        args.append('-compactNative')
    if project=='rel' or compact:
        # A failed alternate renderer build can leave the disposable settings on Vulkan.
        shutil.copyfile(Path(__file__).with_name('Backend.cs'), folder/'Assets/SweetHalloween/Editor/Backend.cs')
        args[args.index('CampaignAndroidBuild.BuildQaApk')]='Backend.NativeGles'
    if project=='rel':
        if any(d.is_dir() and any(d.iterdir()) for d in (folder/'Assets').rglob('GlossyV*')):
            raise ValueError('unexpected packs')
        args.append('-localReleaseQA')
    try:
        path.write_bytes(updated)
        subprocess.run(args,check=True)
        if not destination.is_file():
            raise ValueError('missing APK')
    finally:
        path.write_bytes(before)


if __name__=='__main__':
    root=Path(sys.argv[1]).resolve()
    if Path('Builds').resolve() not in root.parents:
        raise ValueError('expected Builds subdirectory')
    # Re-enable the project's existing internal art only in Development.
    build(root,'dev','visual','VillageArt.cs',
          lambda _: Path('Assets/SweetHalloween/Scripts/GUI/VillageArt.cs').read_bytes())
    # Cap zero leaves the device resolution intact, without writing preferences.
    build(root,'rel','gles','VillageScreen.cs',
          lambda data:data.replace(b'int cap = 720;',b'int cap = 0;'))

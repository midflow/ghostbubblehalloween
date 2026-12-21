"""Use the audited QA build path in a disposable project with bundle output.
No custom keystore, release signing, or changes to the primary project.
"""
from pathlib import Path
import hashlib,os,shutil,subprocess,sys,zipfile
from ProbePractice import require,inject

def run(root):
    require(root.is_relative_to(Path('Builds').resolve()),'use Builds')
    host=root/'bundle-host'
    host.mkdir()
    for name in ('Assets','ProjectSettings','Packages','docs'):
        shutil.copytree(name,host/name)
    script=host/'Assets/SweetHalloween/Editor/CampaignAndroidBuild.cs'
    inject(script,'output.EndsWith(".apk",','output.EndsWith(".aab",')
    inject(script,'EditorUserBuildSettings.buildAppBundle = false;', 'EditorUserBuildSettings.buildAppBundle = true;')
    inject(script,'bool development = Array.IndexOf(arguments,"-localReleaseQA")<0;', 'const bool development = true;')
    out=root/'internal.aab'
    result=subprocess.run([os.environ['UNITY_EDITOR'],'-batchmode','-quit','-projectPath',str(host),
        '-buildTarget','Android','-executeMethod','CampaignAndroidBuild.BuildQaApk',
        '-campaignApkOutput',str(out),'-logFile',str(root/'bundle.log')])
    result.check_returncode()
    with zipfile.ZipFile(out) as z:
        require(z.testzip() is None and {'BundleConfig.pb','base/manifest/AndroidManifest.xml',
            'base/lib/arm64-v8a/libil2cpp.so'}<=set(z.namelist()),'invalid development bundle')
    print('Internal development AAB only',out.stat().st_size,hashlib.sha256(out.read_bytes()).hexdigest())

if __name__=='__main__': run(Path(sys.argv[1]).resolve())

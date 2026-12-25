"""Stage only public Google Play validation material, never signing credentials."""
from pathlib import Path
import base64,re,shutil,sys

def stage(sdk,host):
    root=Path('Builds/G09').resolve()
    if host.absolute()!=host.resolve() or not host.is_relative_to(root) or host.name!='sdk':
        raise ValueError('isolated G09 host required')
    public=sdk/'Assets/PlayLicense.cs'
    match=re.fullmatch(r'internal static class PlayLicense \{ internal const string PublicKey="([A-Za-z0-9+/=]{392})"; \}',public.read_text().strip())
    if not match or not base64.b64decode(match[1],validate=True).startswith(bytes.fromhex('30820122300d06092a864886f70d010101')):
        raise ValueError('expected app public verification data')
    assets=host/'Assets'
    if any((assets/(f+'.cs')).exists() for f in ['PlayLicense','ProductionShop','ProductionCatalog','QaGuide','CupProbe']):
        raise ValueError('not an isolated checkout host')
    with (assets/'Resources/SeasonVerification.txt').open('x') as f:
        f.write(match[1])
    for name in ['TetPlay','SeasonReceipts','SeasonStoreChecks']:
        target=assets
        shutil.copyfile(Path(__file__).with_name(name+'.cs'),target/(name+'.cs'))

if __name__=='__main__':
    stage(*map(Path,sys.argv[1:]))

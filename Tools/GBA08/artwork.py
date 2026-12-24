"""Reconstruct the private Release artwork from pinned inputs, never execute archive code."""
from pathlib import Path
import json, shutil, sys, tempfile, zipfile

tools = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(tools/'GBA07F'), str(tools/'GBA07B'), str(tools/'GBA06D2')]
import stage_f, stage, spells, gemini
from stage import check, sha, write

manifest = Path(__file__).with_name('artwork.json')
base = Path('Assets/SweetHalloween/Resources')


def collect(out, downloads, handoff):
    check(not out.exists() and out.resolve().is_relative_to(Path('Builds').resolve()), out)
    root = out/base
    root.mkdir(parents=True)
    for i in range(2,5):
        src = base/f'GlossyV0{i}'
        for p in src.iterdir():
            if p.name.endswith(('.png', '.png.meta')):
                check(p.is_file() and p.absolute()==p.resolve(),p)
                (root/src.name).mkdir(exist_ok=True)
                shutil.copyfile(p,root/src.name/p.name)
    template = root/'GlossyV02/bubble_blue_moon.png.meta'
    def image(folder,slot,data,size,ppu,**kwargs):
        path = root/'Seasons'/folder
        path.mkdir(exist_ok=True,parents=True)
        write(path,dict(id=folder,assets=[]),dict(slot=slot,width=size[0],height=size[1],
              ppu=ppu,**kwargs),data,template)
    masks = downloads/'GhostBubbleAdventure_GBA06C_ProductionArt_v1.zip'
    check(sha(masks.read_bytes())==gemini.APPROVED,masks)
    with zipfile.ZipFile(masks) as archive:
        for color,data in stage.read(downloads/'GBA07A_Codex_Input.zip').items():
            image('G07Faces','normal.'+color,data,(416,416),560)
            name, = [n for n in archive.namelist() if n.startswith('runtime/shared/assist/assist_'+color+'_')]
            image('G07Faces','assist.'+color,archive.read(name),(416,416),560)
    for slot,data in spells.read(downloads/'GBA07A_Special_Review.zip').items():
        image('G07Spells',slot,data,(512,512),100)
    with tempfile.TemporaryDirectory(dir=out) as work, zipfile.ZipFile(handoff) as archive:
        pack = Path(work)
        for name in archive.namelist():
            if name == 'THEME_ASSET_MANIFEST.json' or name.startswith('Runtime/') and name.endswith('.png'):
                check((pack/name).resolve().is_relative_to(pack.resolve()),name)
                archive.extract(name,pack)
        for r in stage_f.validate(pack):
            image('G07F',r['id'],(pack/r['file']).read_bytes(),r['size'],r['ppu'],
                  pivot=[r['pivot'][k] for k in 'xy'],border=r['borderLBRT'])
        (root/'Seasons/G07F/complete.txt').write_text('07E')


def inventory(src):
    result={}
    for p in sorted(src.rglob('*')):
        check(not p.is_symlink(),p)
        if p.is_file():
            result[str(p.relative_to(src))]=sha(p.read_bytes())
    return result


def install(src,host):
    from CampaignJourney import write_candidates
    check(host.absolute()==host.resolve() and host.name=='sdk' and
          host.is_relative_to(Path('Builds').resolve()),host)
    hashes=json.loads(manifest.read_text())
    check(inventory(src)==hashes,'unexpected art inventory or digest')
    check(not (host/base/'Seasons').exists(),'fresh host required')
    for name,digest in hashes.items():
        path=host/name
        check(path.resolve()==path and (not path.exists() or sha(path.read_bytes())==digest),name)
        path.parent.mkdir(exist_ok=True,parents=True)
        shutil.copyfile(src/name,path)
    (host/'Masks').mkdir()
    for color in stage.COLORS:
        shutil.copyfile(host/base/f'Seasons/G07Faces/assist_{color}.png',host/'Masks'/f'{color}.png')
    folder=host/base/'Levels'
    write_candidates(folder)
    check({p.stem for p in folder.glob('*.txt')}=={str(i) for i in range(1,151)},'campaign IDs')
    check(sha(b''.join((folder/f'{i}.txt').read_bytes() for i in range(1,151)))==
          Path(__file__).with_name('campaign.sha256').read_text().strip(),'campaign content')
    shutil.copyfile(tools/'GBA08/ReleaseArt.cs',host/'Assets/Editor/ReleaseArt.cs')


if __name__=='__main__':
    sys.path.insert(0,str(tools))
    command,src,*args=sys.argv[1:]
    src=Path(src).absolute()
    if command=='collect':
        collect(src,*map(Path,args))
        check(inventory(src)==json.loads(manifest.read_text()),'artwork mismatch')
    elif command=='install':
        install(src,Path(args[0]))
    else:
        raise ValueError(command)

"""Extend the approved normal Guest, without changing the base art catalog."""
import sys, os, zipfile, io, shutil
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'GBA07A'))
from stage import patch, check, sha, Image, write

DIGEST='ef9b33502ea90f2bfde969fa0e648f973d69e324003583dd6a3ea1f63a7d11b2'
NAMES='pumpkin_bomb witch_rocket thunder_spell rainbow_orb ghost_orb inferno_ball'.split()

def read(file):
    data=file.read_bytes()
    check(sha(data)==DIGEST,'unapproved Special pack')
    with zipfile.ZipFile(io.BytesIO(data)) as z:
        hashes={line[66:]:line[:64] for line in z.read('SHA256SUMS.txt').decode().splitlines()}
        check(set(hashes)=={p.filename for p in z.infolist() if not p.is_dir()}-{'SHA256SUMS.txt'},'inventory')
        for key,digest in hashes.items():
            check(sha(z.read(key))==digest,key)
        result={}
        for name in NAMES:
            buf=z.read('Sprites/'+name+'.png')
            with Image.open(io.BytesIO(buf)) as im:
                check(im.mode=='RGBA' and im.size==(512,512) and im.getbbox()==(37,37,475,475),name)
            result['special_'+name]=buf
        return result

def install(file):
    host=Path('Builds/G04/sdk/Assets')
    check(host.absolute()==host.resolve() and os.environ.get('GB_QA05')=='1'
          and os.environ.get('GB_VARIANT')=='probe','requires Guest')
    root=host/'SweetHalloween/Resources'
    dest=root/'Seasons/G07Spells'
    check(dest.absolute()==dest.resolve() and (dest.parent/'G07Faces').is_dir(),'missing 07A')
    images=read(file)
    dest.mkdir()
    for key,data in images.items():
        write(dest,dict(id='G07Spells',assets=[]),dict(slot=key,width=512,height=512,ppu=100),
              data,root/'GlossyV02/bubble_blue_moon.png.meta')
    shutil.copyfile(Path(__file__).with_name('OriginalSpells.cs'),host/'OriginalSpells.cs')
    patch(host/'OriginalFaces.cs','"gba07", false','"gba07", true')
    patch(host/'CupProbe.cs','OriginalFaces.Configure(intent);','OriginalFaces.Configure(intent); OriginalSpells.Configure(intent);')
    patch(host/'CupProbe.cs','var pair=OriginalFaces.Pair();','OriginalSpells.Probe(g); var pair=OriginalFaces.Pair();')
    scripts=host/'SweetHalloween/Scripts'
    gui=scripts/'GUI'
    # Decorative uses (gift, Boss HP, mode picker) must still resolve the old artwork.
    patch(gui/'VillageScreen.cs','    Image Picture(Transform parent,string id,float x,float y,float size)',
        '''    Image SpellPicture(Transform parent,string id,float x,float y,float size)
    {
        var image = Picture(parent,id,x,y,size);
        image.sprite = OriginalSpells.SpriteFor(id);
        image.enabled = image.sprite != null;
        return image;
    }

    Image Picture(Transform parent,string id,float x,float y,float size)''')
    for name in ('VillageScreen','AdventurePanels','VillageHud'):
        path=gui/(name+'.cs')
        for line in path.read_text().splitlines():
            if 'Picture(' in line and 'VillageArt.Special(' in line:
                patch(path,line,line.replace('Picture(','SpellPicture('))
    patch(gui/'VillageHud.cs','VillageArt.Load(VillageArt.Special(kind))','OriginalSpells.SpriteFor(VillageArt.Special(kind))')
    display=scripts/'Specials/SpecialDisplay.cs'
    for expr in ('kind switch','"special_witch_rocket"'):
        patch(display,'VillageArt.Load('+expr,'OriginalSpells.SpriteFor('+expr)

if __name__=='__main__':
    install(Path(sys.argv[1]))

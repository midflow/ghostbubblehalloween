"""Stage the privately approved 06C v1 only. Never run scripts from an art bundle."""
from pathlib import Path
import sys, json, zipfile, io, tempfile, shutil
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'GBA06D1'))
from art import WORLDS, check, unique, sha, profile, logic_slot, write, Image, SIZE, NORMAL

APPROVED='696ab5ee9d7aad0b96a838197ea3d29735808b9a6ae5854bd1f4e65f36508a3a'
# Inner ellipse in 512 px top-left coordinates, followed by full occlusion Y.
RIMS={'classic':(252,94,115,40,281),'halloween':(256,122,135,41,302),
      'lunar_new_year':(256,94,125,35,282),'christmas':(256,180,182,105,389)}
NAMES={'bg_top_rail':'rail','bg_ground_pedestal':'ground','cup_score_glow':'cup.glow',
       'cup_contact_shadow':'cup.shadow','cup_vfx_particle':'cup.particle',
       'btn_swap':'swap','theme_thumb':'thumbnail','booster_slot_normal':'booster'}
def stage(package,root):
    data=package.read_bytes()
    check(sha(data)==APPROVED,'unapproved input')
    dest=root/'Seasons'
    check(root.resolve()==root.absolute() and str(root.resolve()).endswith('/Builds/G04/sdk/Assets/SweetHalloween/Resources')
          and not dest.exists() and not dest.is_symlink() and not dest.with_suffix('.meta').exists(),'requires clean Guest')
    with zipfile.ZipFile(io.BytesIO(data)) as z, tempfile.TemporaryDirectory(dir=root.parents[2]) as tmp:
        sums={x[66:]:x[:64] for x in z.read('SHA256SUMS.txt').decode().splitlines()}
        check(len(sums)==248 and set(sums)==set(z.namelist())-{'SHA256SUMS.txt'},'inventory')
        for name,digest in sums.items():check(sha(z.read(name))==digest,name)
        m=json.loads(z.read('docs/THEME_ASSET_MANIFEST.json'),object_pairs_hook=unique)
        used=set()
        for theme in WORLDS:
            p=profile(theme)
            x,y,rx,ry,end=RIMS[theme]
            p.update(mouthX=x/512,mouth=y/512,radiusX=rx/512,radiusY=ry/512,depth=end/512)
            folder=Path(tmp)/'Seasons'/theme
            folder.mkdir(parents=True)
            assets=m['themes'][theme]['assets']
            check(len(assets)==44 and sum(r['is_base_72'] for r in assets.values())==18,theme)
            slots=set()
            for key,r in list(assets.items())+list(m['shared']['assist'].items()):
                shared=key.startswith('assist_')
                slot='assist.'+key.split('_')[1] if shared else NAMES.get(key,logic_slot(key))
                name=r['path']
                check(slot not in slots and sums[name]==r['sha256'],name)
                slots.add(slot)
                used.add(name)
                buf=z.read(name)
                with Image.open(io.BytesIO(buf)) as im:
                    im.load()
                    w,h=im.size
                    check(im.format=='PNG' and [w,h]==(r.get('size_px') or [r['width'],r['height']]),name)
                    if slot in NORMAL:
                        box=im.getchannel('A').point(lambda v:255 if v>=128 else 0).getbbox()
                        check(367<=box[2]-box[0]<=370,name)
                    if slot in SIZE and slot!='stage':check((w,h,r['ppu'])==SIZE[slot],slot)
                    if slot=='stage':check((w,h)==(1080,1440),name)
                row=dict(slot=slot,width=w,height=h,ppu=r['ppu'],pivot=r['pivot'],border=r.get('border_lbrt',[0]*4))
                # Generate stable metadata for the editor-composited variants.
                write(folder,p,row,buf,root/'GlossyV02/bubble_blue_moon.png.meta')
            check(set(SIZE)<=slots and len(slots)==49,theme)
            (folder/'skin.json').write_text(json.dumps(p,indent=2))
            print(theme,len(slots),'mouth',x,y,'occlusion',end)
        check(len(used)==181 and used=={n for n in sums if n.startswith('runtime/') and n.endswith('.png')},'coverage')
        (Path(tmp)/'Seasons').rename(dest)
if __name__=='__main__':
    stage(Path(sys.argv[1]),Path('Builds/G04/sdk/Assets/SweetHalloween/Resources'))

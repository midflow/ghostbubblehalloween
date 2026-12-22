"""Prepare reviewed season data outside Assets. Never execute package code."""
from pathlib import Path, PurePosixPath
import hashlib,io,json,re,stat,zipfile,unicodedata,shutil,uuid,argparse,tempfile
from PIL import Image
import yaml
WORLDS=('classic','halloween','lunar_new_year','christmas')
ACCENTS=('#70F4BC','#FF9440','#FFD441','#8DEFFF')
NORMAL=['normal.'+x for x in ('blue','red','green','purple','yellow')]
SPECIAL=['special.'+x for x in ('pumpkin_bomb','witch_rocket','thunder_spell','rainbow_orb','ghost_orb','inferno_ball')]
CORE=NORMAL+SPECIAL+['cup.front','cup.back','shooter','mascot','obstacle.stone']
SIZE={**dict.fromkeys(NORMAL,(416,416,560)),**dict.fromkeys(SPECIAL+['cup.front','cup.back','obstacle.stone'],(512,512,100)),
      'shooter':(448,448,100),'mascot':(448,448,590),'cup.plate':(256,128,100),'stage':(1080,2400,100)}
def check(ok,key):
    if not ok:raise ValueError(str(key))
def canonical(name):
    name='lunar_new_year' if name=='tet_viet' else name
    check(name in WORLDS,name)
    return name
def sha(data):return hashlib.sha256(data).hexdigest()
def profile(id):
    return dict(id=id,version=1,accent=ACCENTS[WORLDS.index(id)],lanes=[x/720 for x in (92,224,360,496,628)],mouth=.22,depth=.74,width=.166,assets=[])
def unique(pairs):
    result={}
    for k,v in pairs:
        check(k not in result,'duplicate field '+k)
        result[k]=v
    return result

def logic_slot(key):
    if key.startswith('bubble_'):return 'normal.'+key[7:]
    if 'special.'+key in SPECIAL:return 'special.'+key
    return {'obstacle':'obstacle.stone','shooter_base':'shooter','score_cup_front':'cup.front',
            'score_cup_back':'cup.back','score_cup_plate':'cup.plate','boo_happy':'mascot',
            'bg_stage_20x9':'stage'}.get(key,key)

def validate(z):
    seen=set()
    check(len(z.infolist())<20000 and sum(f.file_size for f in z.infolist())<2**32,'size')
    for f in z.infolist():
        n=f.filename
        key=unicodedata.normalize('NFC',n.rstrip('/')).casefold()
        check(key and key not in seen and not re.search(r'[\\:\x00-\x1f]',n) and not n.startswith('/') and '..' not in PurePosixPath(n).parts and
              str(PurePosixPath(n))==n.rstrip('/') and not stat.S_ISLNK(f.external_attr>>16) and f.file_size<=256*1024**2,n)
        seen.add(key)
    check(not z.testzip(),'CRC')
    hashes={}
    for l in z.read('SHA256SUMS.txt').decode().splitlines():
        h,n=l.split('  ',1)
        check(n not in hashes and sha(z.read(n))==h,n)
        hashes[n]=h
    check(set(hashes)=={f.filename for f in z.infolist() if not f.is_dir()}-{'SHA256SUMS.txt'},'inventory')
    m=json.loads(z.read('THEME_ASSET_MANIFEST.json'),object_pairs_hook=unique,parse_constant=lambda x:check(False,x))
    check(type(m['version'])==int and m['version']==1,'version')
    files=set()
    groups={}
    for a in m['assets']:
        id=canonical(a['theme'])
        slot=logic_slot(a.get('logic_id',a.get('slot','')))
        check(a.get('slot',slot)==slot,'conflicting ID')
        a['slot']=slot
        if slot not in SIZE:
            check(slot.startswith(('assist.','obstacle.','cup.','vfx.','button.','ground.')) or slot in
                  ('hud','panel','rail','boss','booster','next','swap','ground','walls','pop','ambient','victory','defeat'),slot)
        name=a['path']
        check(re.fullmatch('[a-z][a-z0-9_.]*',slot) and '..' not in slot and name not in files and
              name.startswith('runtime/'+a['theme']+'/') and name.endswith('.png') and
              not re.search('preview|mockup|fixture|draft|concept',name.casefold()) and a.get('status')=='approved' and a.get('baked_text') is False,name)
        check(not re.search(r'\b(100|500|1000)\b',name.replace('_',' ')),name)
        files.add(name)
        rows=groups.setdefault(id,{})
        check(all(k.replace('.','_')!=slot.replace('.','_') for k in rows),slot)
        rows[slot]=a
        with Image.open(io.BytesIO(z.read(name))) as im:
            w,h=im.size
            check(im.format=='PNG' and max(w,h)<=4096 and [w,h]==[a['width'],a['height']] and not im.is_animated,name)
            if slot!='stage':
                check(im.mode=='RGBA' and im.getextrema()[3][0]==0 and im.getextrema()[3][1]>127,name)
                if slot in NORMAL:
                    bbox=im.getchannel('A').point(lambda x:255 if x>=128 else 0).getbbox()
                    check(367<=bbox[2]-bbox[0]<=370,'alpha body '+slot)
        check(all(type(a[k])==int for k in ('width','height','ppu')),name)
        if slot.startswith('obstacle.'):check((w,h,a['ppu'])==(512,512,100),slot)
        if slot.startswith('assist.'):check((w,h,a['ppu'])==(416,416,560),slot)
        check(a['pivot']==[.5,.5] and 0<a['ppu']<=4096 and (w,h,a['ppu'])==SIZE.get(slot,(w,h,a['ppu'])),slot)
        l,b,r,t=a['border']
        check(all(type(v)==int and v>=0 for v in a['border']) and l+r<w and b+t<h and (slot!='cup.plate' or min(l,b,r,t)>0),slot)
    check(groups and {n for n in hashes if n.startswith('runtime/')}==files,'unmapped')
    for id,rows in groups.items():
        check(set(SIZE)<=rows.keys(),id+' incomplete')
        for a in rows.values():check({logic_slot(dep) for dep in a.get('requires',[])}<=rows.keys(),a['slot'])
        check(hashes[rows['cup.front']['path']]!=hashes[rows['cup.back']['path']],'duplicate cup layers')
    return groups
def write(root,p,row,data,template):
    slot=row['slot']
    dest=root/(slot.replace('.','_')+'.png')
    dest.write_bytes(data)
    meta=yaml.safe_load(template.read_text())
    identity='gba06/'+root.parent.name+'/'+p['id']+'/'+slot
    meta['guid']=sha(identity.encode())[:32]
    tex=meta['TextureImporter']
    tex.update(spriteMode=1,spritePixelsToUnits=row['ppu'],alignment=9,spriteMeshType=0,spriteExtrude=1,
               spritePivot=dict(zip('xy',row.get('pivot',[.5,.5]))),spriteBorder=dict(zip('xyzw',row.get('border',[0]*4))),alphaIsTransparency=1,isReadable=0,nPOTScale=0)
    tex['mipmaps'].update(enableMipMap=0,sRGBTexture=1)
    tex['textureSettings'].update(filterMode=1,wrapU=1,wrapV=1)
    tex['spriteSheet']['spriteID']=sha((identity+'sprite').encode())[:32]
    for platform in tex['platformSettings']:
        platform.update(maxTextureSize=4096)
        if platform['buildTarget']=='Android':platform.update(overridden=1,textureFormat=50 if slot=='stage' else 48)
    dest.with_suffix('.png.meta').write_text(yaml.safe_dump(meta,sort_keys=False))
    p['assets'].append({k:row[k] for k in ['slot','width','height','ppu']})
def fixtures(src,resource):
    check(resource.resolve()==resource.absolute() and str(resource.resolve()).endswith('/Builds/G04/sdk/Assets/SweetHalloween/Resources'),'not isolated')
    dest=resource/'D1Preview'
    check(not dest.exists() and not dest.is_symlink(),'existing preview')
    for id in WORLDS:
        root=dest/id
        root.mkdir(parents=True)
        p=profile(id)
        for slot in CORE:
            name={'mascot':'boo_happy','obstacle.stone':'special_obstacle'}.get(slot,slot.replace('normal.','bubble_').replace('.','_'))
            data=(src/('tet_viet' if id=='lunar_new_year' else id)/(name+'.png')).read_bytes()
            im=Image.open(io.BytesIO(data))
            w,h=im.size
            ppu=round(im.getchannel('A').getbbox()[2]-im.getchannel('A').getbbox()[0])/.658 if slot in NORMAL else 100
            write(root,p,dict(slot=slot,width=w,height=h,ppu=ppu),data,resource/'GlossyV02/bubble_blue_moon.png.meta')
        (root/'skin.json').write_text(json.dumps(p))

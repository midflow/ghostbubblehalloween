"""Audit the private Gemini input and publish only measurements / hash references."""
from art import *
import csv
def generate(source,output):
    output.mkdir(exist_ok=True,parents=True)
    for line in (source/'INPUT_SHA256SUMS.txt').read_text().splitlines():
        h,n=line.split('  ',1)
        path=source/n
        check(path.resolve().is_relative_to(source.resolve()) and path.is_file() and sha(path.read_bytes())==h,n)
    items=[]
    for a in csv.DictReader((source/'WORKLIST.csv').open()):
        id=canonical(a['theme'])
        slot=logic_slot(a['logic_id'])
        check(id==a['target_theme'] and slot in SIZE,a)
        w,h,u=SIZE[slot]
        check((a['canvas_px'],a['ppu'])==(f'{w}x{h}',str(u)),a)
        fixture={'mascot':'boo_happy','obstacle.stone':'special_obstacle'}.get(slot,slot.replace('normal.','bubble_').replace('.','_'))
        src=source/'B/06_isolated_sprites_preview'/a['theme']/(fixture+'.png')
        row=dict(theme=id,logic_id=a['logic_id'],slot=slot,concept=a['visual_concept'],width=w,height=h,ppu=u,
                 targetASTCBytes=((w+5)//6)*((h+5)//6)*16 if slot=='stage' else ((w+3)//4)*((h+3)//4)*16,
                 status='pending_approval',preview=None)
        if src.is_file():
            with Image.open(src) as im:
                bbox=im.getchannel('A').getbbox()
                row['preview']=dict(relative=src.relative_to(source).as_posix(),sha256=sha(src.read_bytes()),size=list(im.size),
                                    ppu=(bbox[2]-bbox[0])/.658 if slot in NORMAL else 100,alphaBounds=bbox)
        items.append(row)
    check(len(set((a['theme'],a['slot']) for a in items))==72 and sum(bool(x['preview']) for x in items)==64,'coverage')
    (output/'THEME_ASSET_MANIFEST.json').write_text(json.dumps(dict(version=1,usage='reference only, not an import package',
            original='preserved via GlossyV02/03/04',alias={'tet_viet':'lunar_new_year'},assets=items),ensure_ascii=False,indent=2)+'\n')
    print('72 targets, 64 QA references, acceptance pending')
    print('ASTC bytes per 18-slot set',sum(x['targetASTCBytes'] for x in items if x['theme']=='classic'))
if __name__=='__main__':
    import sys
    generate(Path(sys.argv[1]),Path(sys.argv[2]))

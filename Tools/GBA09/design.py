"""Build the private, offline Design Agent folder. Only approved local input bytes."""
import html, sys, json, shutil
from pathlib import Path
from tet_art import old_art, ROOT, DOC, schema, inspect_png, check, sha

def export(art,source,out):
    check(out.absolute()==out.resolve() and out.is_relative_to(ROOT/'Builds/G09') and not out.exists(),'new private output only')
    items=list(old_art(source))
    check((DOC/'TET_CONTRACT.json').read_text()==schema(items),'catalog drift')
    out.mkdir(parents=True)
    for file in DOC.glob('*.*'):
        if file.suffix in ('.json','.md','.csv'): shutil.copyfile(file,out/file.name)
    shutil.copyfile(DOC.parent/'GBA06A/CUP_ANCHORS.json',out/'CUP_ANCHORS.json')
    parts=['''<!doctype html><html lang="vi"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Xuân Phú Quý · Design</title><style>body{background:#211a35;color:#fff6e1;font:16px/1.6 system-ui;margin:auto;max-width:1100px;padding:4%}h1,h2,a{color:#ffe193}
section{display:grid;grid-template-columns:repeat(auto-fit,minmax(198px,1fr));gap:12px}
figure{margin:0;background:#372b51;padding:12px;border-radius:12px}img{width:100%;height:188px;object-fit:contain}figcaption{overflow-wrap:anywhere}pre{white-space:pre-wrap;font:inherit}</style>
<h1>Xuân Phú Quý · Tết 2027</h1>Tham chiếu nội bộ · Chưa duyệt phát hành · <a href="PRODUCTION.csv">Danh sách</a> · <a href="TET_CONTRACT.json">Thông số</a> · <a href="CUP_ANCHORS.json">Năm hũ Original</a>
<h2>Original · Guest</h2><section>''']
    def image(key,data,caption):
        f=out/'refs'/(key+'.png')
        f.parent.mkdir(exist_ok=True,parents=True)
        f.write_bytes(data)
        rel=f.relative_to(out).as_posix()
        parts.append(f'<figure><a href="{rel}"><img src="{rel}" alt="{key}"></a><figcaption>{html.escape(caption)}</figcaption></figure>')
    for n in ('home2','play','l1','shot'):
        image('layout/'+n,(ROOT/f'Builds/G17/avtest/{n}.png').read_bytes(),n)
    manifest=json.loads((HERE/'../GBA08/artwork.json').read_text())
    parts.append('</section><h2>Chất liệu, tỷ lệ và hình khối Original</h2><section>')
    keys={'button_primary_orange','button_secondary_purple','panel_purple_witch','character_boo_happy','shooter_pumpkin','score_cup_pumpkin','anchor_rail','logo_ghost_bubble','menu_pumpkin_village','gameplay_pumpkin_village'}
    for name,signature in manifest.items():
        file=art/name
        if file.suffix=='.png' and (file.stem in keys or file.parent.name in ('G07Faces','G07Spells')):
            data=file.read_bytes()
            check(sha(data)==signature,name)
            image('original/'+file.stem,data,file.stem)
    parts.append('</section><h2>GBA-06D2 · Tết · Bản tham chiếu</h2><section>')
    for row,data in items:
        inspect_png(row,data)
        image('tet/'+row['slot'],data,'{slot} · {width} × {height}'.format(**row))
    parts.append('</section><pre>'+html.escape((DOC/'START_HERE_VI.md').read_text())+'</pre></html>')
    (out/'index.html').write_text(''.join(parts))
    print(len(items),'season bindings,',len(list(out.rglob('*.png'))),'private PNG references')
HERE=Path(__file__).resolve().parent
if __name__=='__main__':export(*map(Path,sys.argv[1:]))

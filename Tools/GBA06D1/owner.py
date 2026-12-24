"""Generate an offline visual inspection page in the private delivery directory."""
from pathlib import Path
import sys,json,html,re
from PIL import Image
from statistics import median
from art import WORLDS

def build(root,commit):
    assets=root/'02_VISUAL_REVIEW'
    info=json.loads((root/'03_SCORE_CUPS/CUP_ANCHORS_PROPOSED.json').read_text())
    names=dict(original='Original',classic='Classic',halloween='Halloween',lunar_new_year='Tết Việt',christmas='Christmas')
    sections=[]
    def group(title,body):
        sections.append((title,body))
    def shot(file,caption,prior=False):
        w,h=Image.open(assets/file).size
        return f'<figure><a href="02_VISUAL_REVIEW/{file}"><img alt="{caption}" src="02_VISUAL_REVIEW/{file}"></a><figcaption>{caption}<br>{w} × {h} · Android AVD · {"f1c1e21d" if prior else commit}</figcaption></figure>'
    def gallery(items):return '<div class="grid">'+''.join(items)+'</div>'
    group('Original · trước và sau',gallery([shot('before.png','Original · màn 7 · đối chứng 06A',True),shot('roriginal_7_1729.png','Original · màn 7 · 06D1')]))
    group('Khắc phục chồng lấn',gallery([shot('overlap.png','Classic · fixture màn 7 · trước sửa').replace(commit,'636b8eb8'),shot('cupclassic_720x1600.png','Classic · fixture màn 7 · đã sửa')]))
    group('Chuyển theme',gallery([shot('guide_rescue.png','Halloween · Home · chọn QA Preview'),shot('fresh.png','Original · Home · Guest mới'),shot('switched.png','Halloween · Home · lần 50'),shot('cold.png','Halloween · Home · sau khởi động lại')]))
    group('Bộ bóng và HUD',gallery([shot('r'+id+'_7_1729.png',names[id]+' · màn 7 · '+('runtime' if id=='original' else 'QA Preview')) for id in names]))
    modes=[shot(name+'.png','Halloween · '+label+' · vào màn') for name,label in [('rescue','Rescue 4'),('boss','Boss 3'),('survival','Survival')] if (assets/(name+'.png')).exists()]
    if modes:group('HUD theo chế độ',gallery(modes))
    sprites='<p>Chọn nền và cỡ để kiểm tra alpha. Tất cả ảnh bên dưới là sprite 06B tách rời, chưa duyệt cho phát hành.</p>'
    sprites+=''.join(f'<button onclick="document.body.style.setProperty(\'--bg\',\'{v}\')">{k}</button>' for k,v in [('Đen','#000'),('Trắng','#fff'),('Caro','repeating-conic-gradient(#ccc 0% 25%,#fff 0% 50%) 0 / 16px 16px')])
    sprites+=''.join(f'<button onclick="document.body.style.setProperty(\'--size\',\'{n}px\')">{n} px</button>' for n in (32,48,96,180))
    for id in WORLDS:
        sprites+='<h3>'+names[id]+' · fixture</h3><div class="icons">'
        for p in sorted((assets/'alpha'/id).glob('*.png')):
            sprites+=f'<a href="02_VISUAL_REVIEW/alpha/{id}/{p.name}"><img alt="{p.stem}" title="{p.stem}" src="02_VISUAL_REVIEW/alpha/{id}/{p.name}"></a>'
        sprites+='</div>'
    group('Kiểm tra sprite',sprites)
    group('Năm hũ · cận cảnh',''.join(f'<h3>{names[id]} · màn 7 · 720 × 1280 · AVD · {commit} · {"runtime" if id=="original" else "preview"}</h3><div class="bottom"><img src="02_VISUAL_REVIEW/r{id}_7_1729.png" alt="Hũ {id}"></div>' for id in names))
    group('Bóng rơi · tốc độ 1× và 0,25×',f'<video controls muted playsinline preload="metadata" src="03_SCORE_CUPS/DropVideos/d1cups.mp4"></video><p>Christmas · Android AVD · {commit} · màn 7 · 720 × 1280. Fixture 11 cột. Hai đợt nối tiếp. Hiệu ứng nhận điểm không cấp xu hoặc điểm thật.</p>')
    overlay='<p>Chạm ảnh để xem kích thước gốc. Vàng là khung hũ, hồng là nhãn, xanh lục là miệng, đỏ là điểm cuối. Khung cam là bàn. Original dùng đường rơi cũ.</p><button onclick="document.body.classList.toggle(\'hide\')">Bật / tắt lớp đo</button><div class="grid">'
    for f in info['views']:
        name=f['screenshot']
        overlay+=f'<figure><a class="stack" href="02_VISUAL_REVIEW/{name}"><img alt="{name}" src="02_VISUAL_REVIEW/{name}"><img class="overlay" src="03_SCORE_CUPS/Overlay/{name[:-4]}.svg" alt="Tọa độ"></a><figcaption>{names[f["theme"]]} · fixture màn 7<br>{f["width"]} × {f["height"]} · AVD · {commit}</figcaption></figure>'
    group('Tỷ lệ màn hình và tọa độ hũ',overlay+'</div>')
    mem=(root/'05_PERFORMANCE/mem.txt').read_text()
    samples=[int(v)/1024 for v in re.findall(r'TOTAL PSS:\s+(\d+)',mem)]
    points=' '.join(f'{i*700/(len(samples)-1):.2f},{200-v*.65:.2f}' for i,v in enumerate(samples))
    group('Bộ nhớ Home',f'<p>{len(samples)} mẫu PSS · trung vị {median(samples):.2f} · đỉnh {max(samples):.2f} MiB. Trục dọc 0–308 MiB. Trục ngang theo thứ tự mẫu. Máy ảo, không đo FPS Xiaomi.</p><svg viewBox="0 0 700 200"><path d="M0 5H700 M0 100H700 M0 199H700" stroke="#65567e"/><polyline points="{points}" fill="none" stroke="#78ffe0" stroke-width="3"/></svg>')
    group('Hồi quy và phần còn lại','<pre>'+html.escape((root/'FINAL_REPORT_VI.md').read_text())+'</pre>')
    page="""<!doctype html><html lang="vi"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Ghost Bubble · 06D1</title>
<style>*{box-sizing:border-box}body{--bg:#000;--size:48px;margin:0 auto;padding:3vw;max-width:1180px;background:#100d20;color:#edeafc;font:16px/1.55 system-ui}h1{font-size:clamp(30px,6vw,64px);line-height:1.1}h2{color:#ffca83;margin:3rem 0 1rem}a{color:#8aeee4}nav{display:flex;gap:12px;flex-wrap:wrap}button{background:#392b59;color:white;padding:12px;border-radius:10px;margin:4px;border:1px solid #8d6abd}.grid{display:grid;gap:18px;grid-template-columns:repeat(auto-fit,minmax(min(230px,100%),1fr))}figure{margin:0}figcaption{font-size:14px;padding:8px}img{width:100%;display:block}.grid figure{max-width:420px}.stack{display:block;position:relative}.overlay{position:absolute;inset:0}.hide .overlay{display:none}.icons{display:flex;gap:4px;flex-wrap:wrap;background:var(--bg)}.icons img{width:var(--size);height:var(--size);object-fit:contain}.bottom{height:auto;aspect-ratio:3.8;overflow:hidden;max-width:720px}.bottom img{transform:translateY(-75%)}video{width:min(100%,460px)}pre{white-space:pre-wrap;font:inherit}svg{max-width:780px}</style>
<header>GHOST BUBBLE ADVENTURE　 /　 QA 06D1<h1>Original và bốn thế giới thử nghiệm</h1><p>Android Guest · màn 7 · seed 1729. Ảnh runtime từ máy ảo. Preview thay bóng, Boo, súng và hũ. Nền, rail và HUD dùng lại giao diện hiện có. Chưa phải artwork cuối.</p></header>"""
    page+='<nav>'+''.join(f'<a href="#s{i}">{t}</a>' for i,(t,_) in enumerate(sections))+'</nav>'
    page+=''.join(f'<section id="s{i}"><h2>{t}</h2>{body}</section>' for i,(t,body) in enumerate(sections))+'</html>'
    (root/'OWNER_REVIEW.html').write_text(page)
if __name__=='__main__':build(Path(sys.argv[1]),sys.argv[2])

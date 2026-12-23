"""Run from repo root with Pillow and PyYAML. No writes to Unity projects."""
from pathlib import Path as P
import json,csv,re,hashlib,zipfile,sys,html,io
import yaml
from PIL import Image
root=P('Builds/G05/clean/Builds/G04/sdk/Assets/SweetHalloween/Resources')
out=P('Builds/G07C/final')
out.mkdir(parents=True,exist_ok=False)
src=P('Assets/SweetHalloween/Scripts/GUI')
files={}
def put(path,b):
 h=hashlib.sha256(b).hexdigest()
 if h not in files:
  dest=out/path
  dest.parent.mkdir(exist_ok=True,parents=True)
  dest.write_bytes(b)
  files[h]=path
 return files[h]
def save(path,s):return put(path,s.encode())
def data(name,value):save('Data/'+name+'.json',json.dumps(value,ensure_ascii=False,indent=2))
def csvout(name,rows):
 s=io.StringIO()
 w=csv.DictWriter(s,fieldnames=list(rows[0]))
 w.writeheader();w.writerows(rows)
 save(name+'.csv',s.getvalue())
assets=[];bind=[];coverage=[];work=[];shots={};pal={};layouts={}
def screen(name,path,kind='EMULATOR'):
 f=P(path)
 if f.exists():
  dest=put('Evidence/'+name+'.png',f.read_bytes())
  shots[name]=dest
  layouts[name]=dict(size=Image.open(f).size,evidence=dest)
 else:kind='MISSING';dest=''
 coverage.append(dict(state=name,status=kind,evidence=dest,reason='Reused '+str(f) if dest else 'No capture'))
for f in sorted(P('Builds/G06').glob('ref*.png')):screen('06A_'+f.stem,f)
for k in ['home','board','pause','spells','Bomb','Rocket','Thunder','Rainbow','Ghost','Inferno','shot']:screen('07B_'+k,'Builds/G07B/samsung/'+k+'.png','DEVICE')
for k in ['old-ready','new-ready','old-earned','new-earned','1-selected','2-selected','3-selected']:screen('07B_'+k,'Builds/G07B/avd/'+k+'.png')
for k in ['720x1280_A','720x1280_B','1080x2400_A','1080x2400_B','960x1280_A','960x1280_B','palette_B','assist_B','later','picker','covered_B','obstacles_B']:screen('07A_'+k,'Builds/G07/final/'+k+'.png')
for k in ['defeat','retry','restore','swapped']:screen('07A_'+k,'Builds/G07/samsung/'+k+'.png','DEVICE')
for k in 'Splash Loading Currency Tickets Chapter Locked Stars Modes ModeLevels Info Music Sound Haptic Language Quality Shop Album Daily Plus Confirm Insufficient Error Offline Aim DangerLine Boss Armor Precision TimeAttack ClearAll Endless GhostOrbit WaveRun Victory Continue Exit Tutorial Reward Warning Pressed Selected Disabled FX'.split():
 coverage.append(dict(state=k,status='STATIC_ONLY' if k not in ['Quality','Splash'] else 'MISSING',evidence='',reason='No dedicated runtime observation for this state'))
prefabs={p.stem:p.read_bytes() for p in root.glob('GlossyControls/*.prefab')}
calls={p.name:p.read_text().splitlines() for p in src.glob('*.cs')}
def add(group,key,b,source,meta=None):
 tex=meta['TextureImporter'] if meta else {}
 guid=meta['guid'] if meta else None
 refs=[]
 if guid:
  g=bytes.fromhex(guid)
  for k,v in prefabs.items():
   if any(t in v for t in (g,b''.join(g[i:i+4][::-1] for i in range(0,16,4)),bytes((x%16)*16+x//16 for x in g))):refs.append(k)
 with Image.open(io.BytesIO(b)) as im:
  size=im.size;rgba=im.convert('RGBA');bounds=rgba.getchannel('A').getbbox()
  colors=sorted(rgba.getdata(),key=lambda c:sum(c[:3])) if size[0]*size[1]<500000 else []
  colors=[x for x in colors if x[3]>180]
 aid=group+'.'+key
 if colors:pal[aid]=[colors[int(len(colors)*q)] for q in (.05,.5,.95)]
 path=put('Art/'+group+'/'+key+'.png',b)
 border=tex.get('spriteBorder',dict(x=0,y=0,z=0,w=0))
 eff={'hud_capsule_purple_gold':[90,0,90,0],'panel_purple_witch':[52,50,50,112]}.get(key,[border[i] for i in 'xyzw'])
 lines=[f'{p}:{i}' for p,ls in calls.items() for i,l in enumerate(ls,1) if '"'+key+'"' in l]
 row=dict(id=aid,path=path,source=source,sha256=hashlib.sha256(b).hexdigest(),group=group,type='PNG',size=size,alphaBounds=bounds,ppu=tex.get('spritePixelsToUnits',560 if group=='Guest07A' else 100),pivot=tex.get('spritePivot',dict(x=.5,y=.5)),border=border,effective=eff,guid=guid,fileID=None,atlas=None,importer=tex or None,aliases=refs,sourceLines=lines,layers='Flattened RGBA. Text and glyphs separate',role=key)
 assets.append(row)
 action='KEEP'
 if 'village' in key:action='SCENE'
 elif refs or 'panel' in key:action='RECOLOR'
 elif key.startswith(('score_cup','shooter','anchor_')):action='DECORATE'
 elif not lines and not refs and group=='Original' and not key.startswith('special_'):action='REVIEW'
 state='07B_home';note='Giữ alpha, viền, điểm sáng và bóng đổ. Chỉ đổi sắc thân, tránh vùng chữ.'
 if key.startswith('bubble_') or group=='Guest07A':state='07A_palette_B' if group=='Guest07A' else '07A_720x1280_A';note='Giữ footprint lưới, màu logic và biểu tượng. Không vẽ ra ngoài padding.'
 if 'assist_' in key:state='07A_assist_B'
 if key.startswith('special_'):state='07B_spells' if group=='Guest07B' else '07B_old-earned';note='Không đổi mã phép. Tách ký hiệu khỏi bóng thường. Bảng phép mới không áp dụng icon trang trí.'
 if key.startswith(('gameplay','bonus','character','shooter','score_cup','anchor','hud_','star_','glyph_pause')) or 'Round' in refs:state='07B_board'
 if 'tile' in key:state='06A_refmap'
 if key.startswith(('panel','ribbon')):state='07B_pause'
 if action=='SCENE':note='Giữ chân trời và trục bố cục. Đặt chi tiết ở biên vùng nhìn chung. Tránh lưới, logo và hũ.'
 if action=='DECORATE':note='Chỉ trang trí vành ngoài. Không che miệng, nhãn điểm hoặc trục phóng.'
 slots=refs or [key]
 if key=='button_primary_orange':slots=['Home.Play','Pause.Resume']
 if key=='score_cup_pumpkin':slots=['Cup.'+str(i) for i in range(5)]
 if group=='Guest07B':slots=['SpellOffer','Confirm','Inventory']
 if group=='Guest07A':slots=['Board','Current','Next','Flight']
 for slot in slots:
  bind.append(dict(slot=slot,asset=aid,scene=state,state='reference context',locale=None,layer=None,rect=None,tint=None,font=None,override=None,mask=None,source=lines,method='prefab GUID' if refs else 'static resolver / candidate',evidence=shots[state]))
  work.append(dict(slot=slot,screen=state,source=path,now=key,action=action,invariant='RGBA / pivot / border / PPU',zone=note,output='%dx%d'%size,reference=shots[state]))
for f in sorted(root.glob('GlossyV*/*.png')):
 if 'candidate' in f.name or '_v04' in f.name or (f.parent.name=='GlossyV02' and f.name.startswith('special_')):continue
 add('Shared' if 'glyph_' in f.name else 'Original',f.stem,f.read_bytes(),str(f.relative_to(root)),yaml.safe_load(P(str(f)+'.meta').read_text()))
for group,pack,prefix in [('Guest07A','GBA07A_Codex_Input','Approved/'),('Guest07B','GBA07A_Special_Review','Sprites/')]:
 with zipfile.ZipFile(P.home()/'Downloads'/(pack+'.zip')) as z:
  sums={s[66:]:s[:64] for s in z.read('SHA256SUMS.txt').decode().splitlines()}
  for n in sums:
   b=z.read(n);assert hashlib.sha256(b).hexdigest()==sums[n]
   if n.startswith(prefix):add(group,('special_' if group=='Guest07B' else '')+P(n).stem,b,pack+'.zip/'+n)
with zipfile.ZipFile(P.home()/'Downloads/GhostBubbleAdventure_GBA06C_ProductionArt_v1.zip') as z:
 for k,v in json.loads(z.read('docs/THEME_ASSET_MANIFEST.json'))['shared']['assist'].items():
  b=z.read(v['path']);assert hashlib.sha256(b).hexdigest()==v['sha256'];add('Shared',k,b,v['path'])
for k in ['BeVietnamPro-ExtraBold.ttf','OFL.txt']:put('Art/Shared/'+k,(root/'Village'/k).read_bytes())
for name in ['720x1280','1080x2400','960x1280']:
 m=json.loads(P('Builds/G07/final/'+name+'.json').read_text());assert m['theme']=='original'
 layouts['07A_'+name+'_B'].update(m)
data('CUP_ANCHORS',{k:v['cups'] for k,v in layouts.items() if 'cups' in v})
base=out.parent
put('Data/Unity.txt',(base/'Unity.txt').read_bytes())
live='<h2>Unity Guest · Original</h2><a href="Data/Unity.txt">Prefab và sprite import</a><p>Chọn số để tra nguồn. Số là dòng TSV, tính cả tiêu đề. Khung trước clipping, tọa độ tính từ trái dưới. Enabled không chứng minh pixel hiện ra.</p><section>'
sources={a['source']:a['id'] for a in assets}
for f in sorted((base/'frames').glob('*.tsv'))+sorted((base/'extra').glob('*-1080x2400.tsv'))+sorted((base/'extra').glob('*-960x1280.tsv')):
 scene,ratio=f.stem.split('-')
 width,height=map(int,ratio.split('x'))
 shot=put('Evidence/Editor/'+f.stem+'.png',f.with_suffix('.png').read_bytes())
 trace=put('Data/Editor/'+f.name,f.read_bytes())
 coverage.append(dict(state=f.stem,status='EDITOR',evidence=shot,reason='New Guest Original seed 1729 · '+trace))
 live+=f'<figure>{f.stem} · <a href="{trace}">TSV</a> · <a href="{shot}">PNG sạch</a><svg width="100%" viewBox="0 0 {width} {height}"><image href="{shot}" width="{width}" height="{height}"/>'
 seen=set()
 for n,row in enumerate(csv.DictReader(f.open(),delimiter='\t'),2):
  srcpath=(row['overrideOrEffective'] or row['source']).split('/Resources/')[-1]
  aid=sources.get(srcpath)
  if not aid:continue
  active=row['enabledInHierarchy']=='True'
  bind.append(dict(slot=row['path'],asset=aid,scene=scene,state='enabled' if active else 'inactive',locale='en',ratio=ratio,layer=row['layer'],rect=row['cornersBottomLeftPx'],tint=row['color'],override=row['overrideOrEffective'],mask=row['maskCount'],source=trace,method='Unity row '+str(n),evidence=shot,renderer=row))
  if active and aid not in seen:
   pts=[list(map(float,v.split(','))) for v in re.findall(r'[(]([^)]*)[)]',row['cornersBottomLeftPx'])]
   x,y=[(pts[0][i]+pts[len(pts)//2][i])/2 for i in (0,1)]
   if 0<x<width and 0<y<height:
    seen.add(aid)
    live+=f'<a href="#{aid}"><text x="{x}" y="{height-y}" font-size="{width*.04}" fill="white" stroke="black" stroke-width="{width*.008}" paint-order="stroke" text-anchor="middle"><title>{aid}</title>{n}</text></a>'
 live+='</svg></figure>'
live+='</section>'
assert len([r for r in coverage if r['status']=='EDITOR'])==30
data('ASSETS',assets);csvout('Data/ASSETS',assets);data('BINDINGS',bind);data('LAYOUTS',layouts);data('PALETTE',pal)
data('TYPOGRAPHY',dict(font='BeVietnamPro-ExtraBold',TMP='runtime CreateFontAsset',outline=[.16,.025,.24,1],width=.18,underlay=[.11,.015,.19,.9],offsetY=-.65,dilate=.22,fallback=None,atlas=None))
csvout('Data/COVERAGE',coverage);csvout('CHRISTMAS_WORKLIST',work)
print(len(assets),len(bind),len(shots),len(coverage),[(a['id'],a['aliases']) for a in assets if a['aliases']])
from html import escape
recipes=[
('Play','07B_home','button_primary_orange glyph_play_normal','Primary 520×170, tâm ngang, từ đỉnh safe 64,8%. Mặt cam có sẵn phản sáng, viền và bóng. Glyph 83,3 ở x −145,55 y 1, TMP Play/Chơi tối đa 54, y 3. Giữ nguyên vùng chữ và cạnh tròn 90 px. Click mở map.'),
('Pause','07B_board','round_button_purple glyph_pause_normal','Round 102×102 tại x 337 trên Status. Glyph giữa 57,12, không vẽ hai vạch vào nút. Chạm để tạm dừng. Không đổi hitbox hoặc thêm chữ.'),
('Capsule','06A_refmap','hud_capsule_purple_gold coin_gold gem_pink','Nền tài nguyên 238×84, y theo band 93,7%. Khi border trống, tạo lại 90/0/90/0. Chỉ kéo phần giữa khi khung đích rộng hơn tỷ lệ nguồn. Multiplier bằng chiều cao sprite chia chiều cao đích. Giữ trống vùng số.'),
('Popup','07B_pause','panel_purple_witch ribbon_purple button_secondary_purple','Lớp tối RGBA .025/.009/.082/.75, thân 788×1160 ở giữa, border hiệu lực 52/50/50/112, multiplier .52. Ribbon 646×280 y 423. Tiêu đề y 458 cỡ 43. Không đè nút hoặc góc khung.'),
('Normal','07A_palette_B','blue_lantern green_potion red_pumpkin purple_bat yellow_pumpkin','07A là năm mặt riêng theo màu. Giữ tâm 208,208, padding và 560 PPU. Lớp trợ năng dùng mask Shared ghép khi export, giữ alpha thân. Không đổi collider hoặc phần che sáp.'),
('Special','07B_spells','special_pumpkin_bomb special_witch_rocket special_thunder_spell special_rainbow_orb special_ghost_orb special_inferno_ball','07B dùng tại lựa chọn, xác nhận, ô phép và rune có ánh xạ. Hình 512, inset 37. Nút chọn icon 65 tại x −88. Quà, trang trí Boss và mode vẫn lấy nguồn cũ. Không dùng ảnh bóng thường thay phép.'),
('Shooter','07B_board','shooter_pumpkin character_boo_happy','SpriteRenderer thứ tự −1, trục theo boxCatapult, tâm hình thấp hơn 0,59 đơn vị, cạnh dài 1,83. Chừa miệng cho current và vùng Swap bên phải. Boo độc lập.'),
('Cups','07A_1080x2400_A','score_cup_pumpkin gameplay_pumpkin_village','Năm ảnh 153×153, y 26 so với nhãn. TMP điểm y 0, cộng điểm y 93. Không tách giả mặt trước hay tạo lỗ va chạm. Chân và bóng theo ảnh gốc. Xem Data/CUP_ANCHORS.json.')]
def img(path):return f'<a href="{path}"><img loading="lazy" src="{path}" alt="{path}"></a>'
page='''<!doctype html><html lang="vi"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Original · Pumpkin Village</title><style>body{margin:auto;padding:3%;max-width:1200px;background:#181126;color:#fff5e6;font:16px/1.55 system-ui}a,h2{color:#ffcf77}main,section{display:grid;grid-template-columns:repeat(auto-fit,minmax(205px,1fr));gap:18px}img{width:100%;max-height:440px;object-fit:contain}article{background:#302340;padding:14px;overflow-wrap:anywhere}nav{position:sticky;top:0;background:#181126;padding:12px 0;z-index:2}input,select,button{max-width:92%;font:inherit;padding:7px}article img{height:145px}.light article img{background:#fff}figure{margin:0}small{color:#dacdea}details{margin:12px 0}summary{cursor:pointer;color:#ffd780} [hidden]{display:none}</style>
<h1>Original · Pumpkin Village</h1><p>07C · PARTIAL · Chỉ dùng nội bộ. Nhấn ảnh để mở nguồn. 06A là bản dựng lại. 07A và 07B là Guest. Không có ảnh chụp Play mới.</p>'''
page+='<main>'+''.join('<figure>'+img(shots[k])+k+'</figure>' for k in ['07B_home','07B_board','07B_pause','07B_spells'])+'</main>'
page+='<nav><a href="#patterns">8 mẫu</a> · <a href="#map">Vùng cắt</a> · <a href="#library">Kho hình</a> · <a href="#screens">Màn hình</a> · <a href="REPORT_VI.md">Báo cáo</a> · <a href="Data/COVERAGE.csv">Độ phủ</a></nav><h2 id="patterns">Cấu tạo và vùng cần bảo vệ</h2>'
for name,k,keys,desc in recipes:
 page+=f'<details id="{name}"><summary>{name}</summary><p>{desc}</p><section>'+img(shots[k])+'<div>'
 for a in assets:
  if a['id'].split('.')[1] in keys.split():
   page+=f'<a href="#{a["id"]}">{a["id"]}</a> · <a href="{a["path"]}">PNG</a><br>'
 page+='</div></section></details>'
page+='<h2 id="map">Vùng nhìn thấy · 941 × 1672</h2><p>Khung nét vàng là vùng còn lại sau cover căn giữa. Cả hai nền cùng kích thước. Trên màn dài, đặt chi tiết nhận diện bên trong hai mép vàng, dưới lưới, phía trên hũ. Vị trí nhà nên ở hai bên để chừa đường ngắm giữa.</p><section>'
for w,h in [(720,1280),(1080,2400),(960,1280)]:
 s=max(w/941,h/1672);x=(941-w/s)/2;y=(1672-h/s)/2
 page+=f'<figure><svg viewBox="0 0 941 1672"><image href="Art/Original/gameplay_pumpkin_village.png" width="941" height="1672"/><rect x="{x}" y="{y}" width="{w/s}" height="{h/s}" fill="none" stroke="gold" stroke-width="9"/></svg>{w}×{h} · cắt mỗi bên {x:.1f}px, mỗi đầu {y:.1f}px</figure>'
page+='</section><h2 id="library">Nguồn và cách dùng</h2><p>Đường dẫn màn là ngữ cảnh tra cứu, không xác nhận mọi sprite đều xuất hiện. REVIEW cần kiểm chứng. Nguồn gộp giữ ánh sáng, bóng, viền trong PNG.</p><input id="query" placeholder="Play, Pause, map, locked…"><select id="src"><option value="">Tất cả nguồn</option>'+''.join(f'<option>{g}</option>' for g in sorted({a['group'] for a in assets}))+'</select><select id="act"><option value="">Mọi hành động</option>'+''.join(f'<option>{g}</option>' for g in sorted({w['action'] for w in work}))+'</select><button onclick="document.body.classList.toggle(\'light\')">Nền sáng / tối</button><main>'
for a in assets:
 uses=[v for v in bind if v['asset']==a['id']]
 w=next(v for v in work if v['source']==a['path'])
 page+=f'''<article id="{a['id']}" data-group="{a['group']}" data-action="{w['action']}">{img(a['path'])}<b>{a['id']}</b><br>{a['size']} · {a['ppu']} PPU<br>L/B/R/T {a['effective']}<br>{w['action']} · {w['zone']}<br>'''+', '.join(v['slot'] for v in uses)+f'''<br><a href="{uses[0]['evidence']}">{uses[0]['scene']}</a><br><small>{' '.join(a['sourceLines'])}</small></article>'''
page+='</main><h2 id="screens">Ảnh gốc tái sử dụng</h2><section>'
for k,path in shots.items():
 page+='<figure>'+img(path)+k+'<details><summary>Ngữ cảnh file</summary>'+''.join(f'<a href="#{v["asset"]}">{v["slot"]}</a> ' for v in bind if v['scene']==k)+'</details></figure>'
page+=live
page+='''</section><h2>Phạm vi</h2>DEVICE · máy thật. EMULATOR · máy ảo. STATIC_ONLY · chỉ tra cứu source. MISSING · thiếu bằng chứng. Xem CSV để biết chi tiết.<script>
const el=id=>document.getElementById(id);
function apply(){document.querySelectorAll("article").forEach(a=>a.hidden=!!((el("src").value&&el("src").value!=a.dataset.group)||(el("act").value&&el("act").value!=a.dataset.action)||!a.textContent.toLowerCase().includes(el("query").value.toLowerCase())))}
document.addEventListener("input",apply);window.onhashchange=()=>{let a=el(location.hash.slice(1));if(a){a.hidden=false;a.scrollIntoView()}};
</script></html>'''
save('OWNER_REVIEW.html',page)
save('START_HERE_VI.md','Mở OWNER_REVIEW.html bằng trình duyệt. Chọn 8 mẫu → Play → PNG. Giữ lớp bóng và viền, tách chữ và glyph. Xem vùng cắt trước khi vẽ. Lọc Guest07A, Guest07B để so với Original. Xem REPORT_VI.md trước khi sản xuất.\n\n'+'\n\n'.join(n+' — '+v for n,_,_,v in recipes))
save('CHRISTMAS_BRIEF_VI.md','Giữ hình nổi 3D, viền sáng, phản quang đỉnh, đáy tối và bóng đổ đã gộp. Giữ tên thương hiệu, chữ TMP và vùng bấm. Chỉ thay màu thân trước khi đề xuất trang trí. Không dùng ảnh ghép làm UI. Nền 9:20 giữ khoảng x 94,3–846,7. Kiểm tra cả ngang 960 và dọc 2400. Dòng REVIEW cần xác nhận trước khi vẽ. Chưa phê duyệt artwork mùa mới.')
save('REPORT_VI.md','''PARTIAL · Unity 6000.3.28f1 · HEAD nguồn 5260a3db571704c629939e02550fe8866ce917cb · Guest 07B 526ce751a9ec9526a424f5c36eae4546974256fa. 87 PNG, 119 liên kết tra cứu (có ứng viên), 47 ảnh lưu từ trước. Không coi mọi liên kết là hiển thị thật. Không phát hành hoặc phân phối lại. 07A_A dùng bóng cũ, 07A_B mới. old-earned dùng 07A, new-earned dùng 07B. Các hình mới không thuộc Production 11.

Đối chiếu tĩnh GUID nhị phân của 7 prefab và GlossySetup. Phần highlight, đường viền và bóng mặt nút gộp trong ảnh. Giá trị nhấn RGB .82/.75/.92 và disabled .78/.74/.82 theo khởi tạo prefab, chưa đo màu cuối. TMP Center auto-size min 15, outline và underlay xem TYPOGRAPHY. Âm click .5. CanvasScaler bị tắt, scale=min(safeWidth/824,safeHeight/1304), gốc UI giữa safe, y hướng lên. Pixel ảnh gốc trái trên, UV trái dưới, border trái dưới phải trên. Camera orthographic cover. PALETTE là mẫu RGB theo tổng kênh tại 5/50/95% pixel alpha >180, không phải màu shader. Hũ theo cột 0–1,2–3,4–6,7–8,9–10. Không có miệng collider riêng.

Bổ sung 30 ảnh Editor và TSV sau layout ở 10 kích thước cho menu/map/game. TSV gồm cả thành phần ẩn. BINDINGS chỉ nối đường dẫn nguồn khớp chính xác. Chưa xác nhận che khuất, chuyển động cuối, mọi alias, popup sau layout và render đối chứng 9-slice EN/VI. Null là chưa đo. Không dùng bộ này làm chứng nhận hoàn tất. Không kiểm thử trình duyệt tương tác. PNG nguồn không đại diện byte texture nén. Không có artwork Noel.''')
save('REPRODUCE.md','See Tools/GBA07C/README.md for Unity capture. Run python3 -B Tools/GBA07C/extract.py with Pillow and PyYAML in the repository root with a fresh output directory. Requires private G05 clean Guest host, G06 ref PNGs, G07 final and Samsung evidence, G07B Samsung and avd evidence and original private 06C, 07A and Special Review archives in Downloads. Do not copy GUIDs into Unity. Reference only.')

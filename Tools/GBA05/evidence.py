"""Export bounded QA evidence. Never import full logcat or mark fixtures as Play traffic."""
from pathlib import Path
import csv,json,re,sys
from collections import Counter
from statistics import median
d=Path('Builds/G05')
out=d/'summary'
out.mkdir(exist_ok=True)
def require(ok,msg):
    if not ok: raise ValueError(msg)
def matrix(file,header,rows):
    with (Path('qa')/file).open('w') as stream:
        w=csv.writer(stream,lineterminator='\n')
        w.writerow(header.split(','))
        w.writerows(rows)
for gate in ['routes','cold','review/casts','review/review','cadence','variable','parity','build']:
    require((d/(gate+'.exit')).read_text().strip()=='0',gate)
for name,rx in [('cold','(?:[A-Z_]*CHECKS?|GB_[A-Z_]+) '),('review/casts','(?:UNITY_CAST|SHOT|CAMPAIGN_SMOKE result=)'),('review/review','(?:ART_REVIEW |ART_OVERFLOW |GB_END |GB_TACTIC )')]:
    lines=[l for l in (d/(name+'.log')).read_text(errors='replace').splitlines() if re.match(rx,l)]
    require(lines and not any('/Users/' in l or '@' in l for l in lines),name)
    (out/(Path(name).name+'.txt')).write_text('\n'.join(lines)+'\n')
casts=re.findall('UNITY_CAST level=(\\d+) pair=(\\w+)\\+(\\w+) target=(\\d+) pulse=clean',(out/'casts.txt').read_text())
for single,filename,n in [(True,'SPECIAL_6_MATRIX.csv',6),(False,'COMBO_21_MATRIX.csv',21)]:
    rows=[[a,b,l,t,'PASS','UNITY_PLAY_MODE','supplied slots, impact and pooled FX cleanup','NOT_RUN'] for l,a,b,t in casts if (b=='None')==single]
    require(len({(a,b) for a,b,*_ in rows})==n,filename)
    matrix(filename,'first,second,level,target,cast,source,scope,physical_review',rows)
spec=json.loads(Path('Builds/G04/sdk/Assets/SweetHalloween/Resources/Adventure/VFX_SPEC.json').read_text())
require(len(spec['events'])==22,'event count')
matrix('VFX_22_MATRIX.csv','event,texture,catalog,per_event_visual_review',[[e['id'],e['texture'],'PASS','PARTIAL' if e['id'].startswith('special_') or e['id'] in ('flame_low','flame_out','combo_explosion') else 'NOT_RUN'] for e in spec['events']])
matrix('AUDIO_HAPTIC_MATRIX.csv','event,physical_mix,physical_vibration',[[e['id'],'NOT_RUN','NOT_RUN'] for e in spec['events']])
rows=list(csv.DictReader(open('qa/campaign_150_matrix.csv')))
wins=[r for r in rows if r['model']=='MODEL_WIN']
print(len(wins),median([int(r['moves']) for r in wins]),median([int(r['remaining']) for r in wins]),sum(int(r['moves'])<=2 for r in wins),Counter(r['casual'] for r in rows))

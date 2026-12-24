"""Contract checks on staged inputs. Runtime acceptance is separate."""
if not __debug__: raise RuntimeError("Assertions required")
from pathlib import Path
import json, itertools, csv
root=Path('Builds/G04/sdk/Assets/SweetHalloween/Resources')
art=root/'Adventure'
paths=dict(line.split('=') for line in (art/'catalog.txt').read_text().splitlines())
assert len(paths)==311
for n in range(1,100):
    assert (root/f'Levels/{n}.txt').read_bytes()==(Path('Assets/SweetHalloween/Resources')/f'Levels/{n}.txt').read_bytes()
for k in ['classic','halloween','lunar_new_year']:
    for slot in ['bg_menu','bg_gameplay','bg_wide','thumbnail','shooter','boo_happy']:
        assert k+':'+slot in paths
world=json.loads((art/'CAMPAIGN_MAP.json').read_text())
assert len(world['scenes'])==10
for i,module in enumerate(world['scenes']):
    assert len(module['levels'])==15
    for j,p in enumerate(module['levels']):
        assert p['level_id']==15*i+1+j and p['chapter_y']==(9-i)*2400+p['y']
        assert 70<=p['x']<=730 and 65<=p['y']<=2335
vfx=json.loads((art/'VFX_SPEC.json').read_text())
fx={x['id']:x for x in vfx['events']}
assert len(fx)==22
for e in fx.values():
    assert 'shared:'+Path(e['texture']).stem.replace('gba_shared_','') in paths
kinds=sorted(k[8:] for k in fx if k.startswith('special_'))
assert len(kinds)==6
assert sorted(tuple(sorted(row['pair'])) for row in vfx['combos'])==list(itertools.combinations_with_replacement(kinds,2))
for c in vfx['combos']:
    assert c['lead'] in c['pair'] and (not c['accent'] or c['accent'] in c['pair'])
print('PASS 311 bindings, 99 XML unchanged, 150 coordinates, 22 FX assets, 21 pairs')

import xml.etree.ElementTree as ET
import re
layouts=set()
for n in range(1,151):
    tree=ET.parse(root/f'Levels/{n}.txt')
    values={x.get('name'):x.get('value') for x in tree.findall('./properties/property')}
    board=tuple(int(x.get('gid','0')) for x in tree.findall('./layer/data/tile'))
    assert len(board)==770 and board not in layouts,n
    layouts.add(board)
    assert set(board)<=set(range(8))|set(range(11,16))|{20},n
    assert int(values['LMT'])>0 and 2<=int(values['COLORS'])<=5,n
    assert int(values['GM'])==board.count(7) and set(board)&set(range(1,7)),n
    if 'OPENING_SHOTS' in values:
        seq=values['OPENING_SHOTS']
        assert re.fullmatch('[1-5](,[1-5])+',seq) and set(map(int,seq.split(',')))<=set(board),n
print('PASS 150 unique layouts with valid tiles, budget, objectives and authored opening colors')

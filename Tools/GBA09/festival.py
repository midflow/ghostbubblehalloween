"""Import checked A+B plus the five approved accessibility overlays into an isolated Guest or Internal host."""
import sys, json, csv
from pathlib import Path
from tet_art import old_art, inspect_png, check, sha, profile, write, verify, DOC, WORLD, ROOT

def inventory(folder,legacy):
    for batch in 'AB':
        verify(folder/batch)
    rows=json.loads((DOC/'TET_CONTRACT.json').read_text())['assets']
    retained={} if legacy.is_dir() else {r['slot']:v for r,v in old_art(legacy) if r['slot'].startswith('assist.')}
    for r in rows:
        key=r['slot']
        if r['action']=='retain':
            if legacy.is_dir():
                # G08 contains the exact five original masks. No duplicate pack needed.
                source=legacy/'Assets/SweetHalloween/Resources/Seasons/G07Faces'/(key.replace('.','_')+'.png')
                check(source.absolute()==source.resolve(),key)
                data=source.read_bytes()
            else:
                data=retained[key]
        else:
            data=(folder/r['batch']/(key+'.png')).read_bytes()
        inspect_png(r,data)
        yield r,data

def destination(key):
    if key in ('btn_pause','btn_help','swap','hud_objective_pill','popup_defeat','popup_victory','popup_pause','event_frame'):
        return 'Reference only • retain glossy prefab + glyph'
    if key.startswith('map_'):return 'TetMap'
    if key.startswith('boss_') and key.count('_')==2 and key.split('_')[1] in ('garden','gate','goat'):return 'SealView'
    if key.startswith('treasure_') or key in ('mission_card','fx_envelope'):return 'TetJournal'
    if key in ('bg_menu','wordmark','boo_wave'):return 'Home'
    if key=='boo_worried':return 'Mode HUD / danger'
    if key.startswith('boo_') or key.startswith('fx_'):return 'SealView'
    if key in ('world_card','invitation','owned','limited','thumbnail'):return 'Festival entry / status'
    if key.startswith('cup.'):return 'CupDepth'
    if key.startswith(('normal.','assist.','special.')):return 'VillageArt / playfield'
    return 'SeasonSkin / mode-specific HUD and stage'

def main(art,legacy,host):
    items=list(inventory(art,legacy))
    ids={r['slot']:sha(data) for r,data in items}
    check(len(ids)==94,'coverage')
    matrix=DOC/'G09G.csv'
    if host=='matrix':
        with matrix.open('w') as f:
            w=csv.writer(f,lineterminator='\n')
            w.writerow(['slot','sha256','binding'])
            for k,v in ids.items():w.writerow([k,v,destination(k)])
        return
    with matrix.open() as f:
        check(ids=={r['slot']:r['sha256'] for r in csv.DictReader(f)},'unapproved revision')
    host=Path(host)
    check(host.absolute()==host.resolve() and host.name=='sdk' and host.is_relative_to(ROOT/'Builds/G09'),'guest host')
    root=host/'Assets/SweetHalloween/Resources'
    dest=root/'Seasons'/WORLD
    check(dest.resolve()==dest and not dest.exists(),'fresh staging')
    dest.mkdir()
    p=profile(WORLD)
    p.update(mouthX=.5,mouth=94/512,radiusX=125/512,radiusY=35/512,depth=282/512)
    optional=profile(WORLD)
    for r,data in items:
        write(dest,p if r['source']=='GBA06D2' else optional,r,data,root/'GlossyV02/bubble_blue_moon.png.meta')
    check(len(p['assets'])==49 and len(optional['assets'])==45,'inventory')
    (dest/'skin.json').write_text(json.dumps(p,indent=2))
    print('G09G: 49 skin slots and 45 optional resources')

if __name__=='__main__':
    main(Path(sys.argv[1]),Path(sys.argv[2]),sys.argv[3])

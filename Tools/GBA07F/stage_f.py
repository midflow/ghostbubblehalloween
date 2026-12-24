import sys,os,json,shutil
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'GBA07A'))
from stage import patch, check, sha, Image, write

def validate(pack):
    raw=(pack/'THEME_ASSET_MANIFEST.json').read_bytes()
    check(sha(raw)=='ed7339aeeeb83f847a76c3ee95afd1ccfe0239cef7ad430037ca980688d40897','manifest')
    rows=json.loads(raw)['assets']
    check(len(rows)==len(set(r['id'] for r in rows))==29,'slots')
    for r in rows:
        path=pack/r['file']
        check(path==pack/'Runtime'/(r['id']+'.png') and path.absolute()==path.resolve(),path)
        check(sha(path.read_bytes())==r['sha256'],path)
        with Image.open(path) as im:
            check(list(im.size)==r['size'] and im.mode==('RGB' if r['id'].startswith('bg_') else 'RGBA'),path)
            im.verify()
    return rows

def install(pack):
    host=Path('Builds/G04/sdk/Assets')
    check(host.absolute()==host.resolve() and os.getenv('GB_QA05')=='1' and os.getenv('GB_VARIANT')=='probe','Guest only')
    root=host/'SweetHalloween/Resources'
    dest=root/'Seasons/G07F'
    check(dest.absolute()==dest.resolve() and (dest.parent/'G07Spells').is_dir(),'07B required')
    rows=validate(pack)
    dest.mkdir()
    for r in rows:
        b=(pack/r['file']).read_bytes()
        check(sha(b)==r['sha256'],r['id'])
        write(dest,dict(id='G07F',assets=[]),dict(slot=r['id'],width=r['size'][0],height=r['size'][1],
            ppu=r['ppu'],pivot=[r['pivot'][i] for i in 'xy'],border=r['borderLBRT']),b,root/'GlossyV02/bubble_blue_moon.png.meta')
    (dest/'complete.txt').write_text('07E')
    editor=host/'Editor/SeasonChecks.cs'
    keys=','.join('"'+r['id']+'"' for r in rows)
    patch(editor,'ComposeAssist();','ComposeAssist();\n        foreach(var key in new[]{'+keys+'}) if(!Resources.Load<Sprite>("Seasons/G07F/"+key)) throw new Exception("Invalid 07F "+key);')
    gui=host/'SweetHalloween/Scripts/GUI'
    with (host/'OriginalSpells.cs').open('a') as f:
        f.write('\n'+Path(__file__).with_name('Christmas.cs').read_text().replace('using UnityEngine;',''))
    patch(host/'CupProbe.cs','_=AdventureArt.Current;', 'Christmas.Enabled=intent.Call<bool>("getBooleanExtra","gba07f",true); _=AdventureArt.Current;')
    patch(host/'OriginalSpells.cs','if (id != null && id.StartsWith','if (Christmas.Active && id!=null && id.StartsWith("special_")) return Christmas.Get(id);\n        if (id != null && id.StartsWith')
    def edit(file,a,b):patch(gui/(file+'.cs'),a,b)
    edit('Adventure','Available => Current!=Original;', 'Available => Current!=Original && !Christmas.Active;')
    edit('Adventure','var target=theme??current;', 'if(theme==null && Christmas.Active) return null;\n        var target=theme??current;')
    edit('Adventure','if(theme==Original) return null;', 'if(theme==Original || (theme=="christmas" && Christmas.Enabled)) return null;')
    edit('Adventure','current=theme;', 'VillageArt.ReleaseSceneArt(); current=theme;')
    edit('SeasonSkin','if(id==AdventureArt.Original) return !preview;', 'if(id=="christmas" && Christmas.Enabled) return !preview && Christmas.Valid();\n        if(id==AdventureArt.Original) return !preview;')
    edit('VillageArt','if(id==AdventureArt.Original)','if(id=="christmas" && Christmas.Enabled) return Christmas.Valid();\n        if(id==AdventureArt.Original)')
    edit('VillageArt','var replacement=SeasonSkin.Find','if(Christmas.Active && Christmas.Resolve(id) is Sprite pilot) return cache[id]=pilot;\n        var replacement=SeasonSkin.Find')
    def screen(a,b):edit('VillageScreen',a,b)
    screen('Sprite originalCapsule;', 'Sprite originalCapsule, winterSwap, winterChip;')
    screen('if(originalCapsule) Destroy(originalCapsule);','if(winterSwap) Destroy(winterSwap); if(winterChip) Destroy(winterChip); if(originalCapsule) Destroy(originalCapsule);')
    screen('var sprite = image.sprite;', '''if(Christmas.Active)
        {
            string slot=type switch {
                "Secondary"=>"button_blue",
                "Round"=>"round_red", "Ribbon"=>"ribbon_red", "Parchment"=>"panel_cream", _=>null
            };
            if(slot!=null) image.sprite=Christmas.Get(slot);
            if(type=="Capsule")
            {
                bool swap=parent.name=="Swap reserve bubble";
                ref Sprite chip=ref (swap ? ref winterSwap : ref winterChip);
                if(!chip)
                {
                    var art=Christmas.Get(swap?"capsule_red":"capsule_blue");
                    chip=Sprite.Create(art.texture,art.rect,Vector2.one*.5f,art.pixelsPerUnit,0,SpriteMeshType.FullRect,new Vector4(90,0,90,0));
                }
                image.sprite=chip;
            }
        }
        var sprite = image.sprite;''')
    screen('new Vector4(52,50,50,112)','Christmas.Active?new Vector4(0,56,0,122):new Vector4(52,50,50,112)')
    screen('body.pixelsPerUnitMultiplier = .52f;', 'body.pixelsPerUnitMultiplier = Christmas.Active?353f/788:.52f;')
    def hud(a,b):edit('VillageHud',a,b)
    hud('if(SeasonSkin.Active!=null && game.scorePots.Length==5)', '''if(Christmas.Active && game.scorePots.Length==5)
            {
                var mount=Node(pot.label.transform,"Depth",0,0,1,1);
                pot.Depth=mount.gameObject.AddComponent<CupDepth>();
                pot.Depth.InstallWinter(cam);
                pot.Caption=Label(mount,"",0,0,43,140,Gold);
                pot.Bonus=Label(mount,"",0,93,56,230,Gold);
                pot.Bonus.raycastTarget=false;
                continue;
            }
            if(SeasonSkin.Active!=null && game.scorePots.Length==5)''')
    hud('var offset = SeasonSkin.Active!=null','if(Christmas.Active) center=new Vector2(225,105);\n        var offset = Christmas.Active || SeasonSkin.Active!=null')
    hud('shooter.transform.SetParent(game.boxCatapult.transform,true);','shooter.transform.SetParent(game.boxCatapult.transform,true);\n        if(Christmas.Active) Christmas.Gun(shooter);')
    edit('CupDepth','void Place()\n    {','''bool winter;
    public void InstallWinter(Camera cam)
    {
        winter=true;
        world=cam;
        root=(RectTransform)transform;
        var canvas=GetComponentInParent<Canvas>().rootCanvas;
        ui=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera??world;
        layout=new SeasonSkin.Profile {mouth=112f/512,depth=.57f,radiusX=140f/512};
        foreach(string key in new[]{"cup_contact","cup","cup_front"})
            Layer(key=="cup_front"?"cup.front":key,Christmas.Get(key),26,153,153);
        glow=Layer("Highlight",Christmas.Get("cup_front"),26,153,153);
        glow.enabled=false;
        Place();
    }
    void Place()
    {
        if(winter)
        {
            Vector3 ProjectPoint(float v)
            {
                var pixel=RectTransformUtility.WorldToScreenPoint(ui,root.TransformPoint(new Vector3(153*2f/512,26+153*(.5f-v),0)));
                return world.ScreenToWorldPoint(new Vector3(pixel.x,pixel.y,-world.transform.position.z));
            }
            MouthWorld=ProjectPoint(layout.mouth);
            CatchWorld=ProjectPoint(layout.depth);
            return;
        }
''')
    edit('CupDepth','float maxDiameter=layout.radiusX*2*120*.9f;', 'float maxDiameter=layout.radiusX*2*(winter?153:120)*.9f;')
    edit('CupDepth','float sink=Mathf.InverseLerp(', 'float sink=winter?Mathf.InverseLerp(102.5f-153*layout.mouth,102.5f-153*layout.depth,pos.y):Mathf.InverseLerp(')

    patch(host/'QaGuide.cs','for(int n=0;n<50;n++)','for(int n=0;n<30;n++)')
    patch(host/'QaGuide.cs','ApplyTheme(AdventureArt.Themes[n%AdventureArt.Themes.Length])','ApplyTheme(n%2==0?"christmas":"original")')

    patch(host/'OriginalSpells.cs','fixture > 3 || !Available()', 'fixture > 3 || (!Christmas.Active && !Available())')
    screen('var b = face.GetComponent<UiButton>();','''if(Christmas.Active && parent==page &&
            (caption==L("Themes","Chủ đề") || caption==L("Shop","Cửa hàng")))
            face.sprite=Christmas.Get("button_red");
        var b = face.GetComponent<UiButton>();''')
    edit('CupDepth','public void InstallWinter(Camera cam)','public void InstallWinter(Camera cam,int index)')
    edit('CupDepth','winter=true;', 'winter=true; lane=index;')
    hud('pot.Depth.InstallWinter(cam);','pot.Depth.InstallWinter(cam,System.Array.IndexOf(game.scorePots,pot));')
    edit('CupDepth','ghost.rectTransform.anchoredPosition=pos;', '''ghost.rectTransform.anchoredPosition=pos;
#if GB_QA05
        if(winter && CupProbe.Fixture)
        {
            var pixel=RectTransformUtility.WorldToScreenPoint(ui,ghost.rectTransform.position);
            var opening=RectTransformUtility.WorldToScreenPoint(ui,root.TransformPoint(new Vector3(153*2f/512,26+153*(.5f-112f/512),0)));
            Debug.Log($"G07_DROP lane={lane} id={ghost.GetInstanceID()} frame={Time.frameCount} dx={pixel.x-opening.x:F3} dy={pixel.y-opening.y:F3}");
        }
#endif''')

    # SaveSettings can be the very first write, before the map owns any counters.
    progress=gui.parent/'Progression/Progress.cs'
    patch(progress,'if (profile.revision > 0) RestoreMissingKeys();','''if (profile.revision == 0)
                {
                    profile.lives = PlayerPrefs.GetInt("Lifes", 5);
                    profile.gems = PlayerPrefs.GetInt("Gems", 5);
                    long.TryParse(PlayerPrefs.GetString("NextLifeUtc"), out profile.lifeDeadline);
                    for (int i = 0; i < BoostKeys.Length; ++i)
                        profile.boosts[i] = Math.Max(0, PlayerPrefs.GetInt(BoostKeys[i]));
                }
                else
                {
                    // Old settings-only Guest snapshot before the first map. Never
                    // reinterpret a persisted empty wallet or an active recovery timer.
                    if (!PlayerPrefs.HasKey("Lauched") && !PlayerPrefs.HasKey("Lifes") &&
                        !PlayerPrefs.HasKey("Gems") && !PlayerPrefs.HasKey("NextLifeUtc") &&
                        PlayerPrefs.HasKey("Language") && profile.lives == 0 &&
                        profile.gems == 0 && profile.lifeDeadline == 0 && profile.bestScore == 0 &&
                        profile.session == null && !Array.Exists(profile.cleared, won => won))
                    {
                        profile.lives = 5;
                        profile.gems = 5;
                    }
                    RestoreMissingKeys();
                }''')
    probe=host/'CupProbe.cs'
    patch(probe,'OriginalSpells.Configure(intent);','''OriginalSpells.Configure(intent);
            if(intent.Call<bool>("getBooleanExtra","artReplay",false) &&
                intent.Call<int>("getIntExtra","qaStage",0)==7 &&
                SystemInfo.deviceModel.ToLowerInvariant().Contains("sdk"))
                PairProbe.Pair=intent.Call<int>("getIntExtra","qaPair",0);''')
    patch(probe,'OriginalSpells.Probe(g);','''if(PairProbe.Pair!=0) { yield return PairProbe.Check(g); yield break; }
        OriginalSpells.Probe(g);''')
    with probe.open('a') as stream:
        stream.write('\n'+Path(__file__).with_name('PairProbe.cs').read_text().replace('using System.Collections;','').replace('using UnityEngine;',''))

if __name__=='__main__':install(Path(sys.argv[1]))

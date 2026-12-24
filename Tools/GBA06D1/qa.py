from pathlib import Path
from art import fixtures
import sys
host=Path('Builds/G04/sdk/Assets')
if sys.argv[1].endswith('.zip'):
    sys.path.insert(0,str(Path('Tools/GBA06D2').resolve()))
    from gemini import stage
    stage(Path(sys.argv[1]),host/'SweetHalloween/Resources')
    export=host/'Editor/VisualExport.cs'
    export.write_text(export.read_text().replace('AdventureAtlas.ApplySettings();','AdventureAtlas.ApplySettings(); SeasonChecks.Run();'))
else:
    fixtures(Path(sys.argv[1]),host/'SweetHalloween/Resources')
p=host/'CupProbe.cs'
t=Path('Tools/GBA06/CupProbe.cs').read_text().replace('Fixture=intent.', '''var theme=intent.Call<string>("getStringExtra","preview");
            _=AdventureArt.Current;
            if(!string.IsNullOrEmpty(theme)) SeasonSkin.Preview(theme);
            Seed=intent.Call<int>("getIntExtra","qaSeed",1729);
            Stage=intent.Call<int>("getIntExtra","qaStage",0);
            Cycle=intent.Call<bool>("getBooleanExtra","cycle",false);
            Fixture=intent.''').replace('public static bool Fixture,Seeded;','public static int Seed=1729,Stage; public static bool Fixture,Seeded,Cycle;')
t=t.replace('pot.label.transform.Find("cup.front")','pot.label.transform.Find(pot.Depth ? "Depth/cup.front":"cup.front")').replace('catchPoint=Point(pos+','catchPoint=Point(pot.Depth ? pot.Depth.CatchWorld : pos+').replace('theme=AdventureArt.Current','theme=SeasonSkin.Active?.Data.id ?? AdventureArt.Current')
t=t.replace('Debug.Log($"GB06_FIXTURE','''foreach(var pot in g.scorePots)
                if(pot.Depth && pot.Depth.ActiveDrops!=0) Debug.LogError("D1 stale drop");
            Debug.Log($"GB06_FIXTURE''')
t=t.replace("public Vector2 pot,catchPoint;","public Vector2 pot,catchPoint,mouth;").replace("catchPoint=Point(","mouth=pot.Depth ? Point(pot.Depth.MouthWorld) : Point(pos),catchPoint=Point(")
p.write_text(t)
q=Path('Tools/GBA05/QaGuide.cs').read_text()
q=q.replace('    void QaGuide()', '''    System.Collections.IEnumerator InspectStage()
    {
        int level=CupProbe.Stage;
        CupProbe.Stage=0;
        yield return new WaitForSecondsRealtime(.6f);
        QueueCampaign(level);
    }
    System.Collections.IEnumerator CycleSkins()
    {
        for(int n=0;n<50;n++)
        {
            yield return ApplyTheme(AdventureArt.Themes[n%AdventureArt.Themes.Length]);
            yield return new WaitForSecondsRealtime(.24f);
            Debug.Log("D1_CYCLE "+n+" "+AdventureArt.Current+" "+Resources.FindObjectsOfTypeAll<Material>().Length+" "+Resources.FindObjectsOfTypeAll<Texture2D>().Length+" "+GetComponentsInChildren<UnityEngine.UI.Button>().Length);
        }
        Debug.Log("D1_CYCLE_DONE");
    }
    void QaGuide()''')
q=q.replace('        int[] levels=', '''        string[] skins={"classic","halloween","lunar_new_year","christmas","off"};
        for(int n=0;n<5;n++)
        {
            string key=skins[n];
            ActionButton(dialog,new[]{"Classic","Hall.","Tết","Xmas","Off"}[n],(n-2)*139,-332,133,()=>{
                if(SeasonSkin.Preview(key)) { Build(); QaGuide(); }
            },h:68);
        }
        int[] levels=''').replace('Local test profile • Campaign shortcuts','QA preview • '+ '" + (SeasonSkin.Active?.Data.id ?? "off") + "' ).replace('Hồ sơ thử • Chọn màn nhanh','QA preview • " + (SeasonSkin.Active?.Data.id ?? "tắt") + "')
(host/'QaGuide.cs').write_text(q)
p=host/'SweetHalloween/Scripts/GUI/VillageScreen.cs'
t=p.read_text().replace('        Build();','''        Build();
#if GB_QA05
        if(scene=="menu" && CupProbe.Stage>0) StartCoroutine(InspectStage());
        if(scene=="menu" && CupProbe.Cycle) { CupProbe.Cycle=false; StartCoroutine(CycleSkins()); }
#endif''',1)
p.write_text(t)

p=host/'SweetHalloween/Scripts/Bubbles/LevelData.cs'
assert 'AttemptSeed=1729;' in p.read_text()
p.write_text(p.read_text().replace('AttemptSeed=1729;', 'AttemptSeed=CupProbe.Seed;'))
p=host/'SweetHalloween/Scripts/Bubbles/mainscript.cs'
p.write_text(p.read_text().replace('        shotAim = aim;', '''        shotAim = aim;
#if GB_QA05
        if(CupProbe.Seeded)
        {
            var reserve=boxSecond.GetComponent<Grid>().Busy;
            Debug.Log($"D1_AMMO {Session.Sequence} {shotColor} {(reserve ? (int)reserve.GetComponent<ColorBallScript>().mainColor : 0)} {LevelData.ShotDraws}");
        }
#endif'''))

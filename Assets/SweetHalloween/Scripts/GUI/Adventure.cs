using System;
using System.Collections.Generic;
using GhostBubble;
using UnityEngine;
using UnityEngine.UI;
using Assets.Plugins.SmartLevelsMap.Scripts;

public static class AdventureArt
{
    const string Key="Adventure.Theme";
    static readonly Dictionary<string,string> paths=new();
    static readonly Dictionary<string,Sprite> loaded=new();
    public const string Original="original";
    static string[] themes;
    public static string[] Themes => themes ??= ThemeArt.Valid()
        ? new[]{Original,ThemeArt.Christmas} : new[]{Original};
    static readonly HashSet<string> warned=new();
    static string current;
    public static string Current {get { Ensure(); return current; }}
    public static bool Available => Current!=Original && Current!=SeasonWorld.Tet && !ThemeArt.Winter;
    public static bool Assist {get;private set;}
    public static string ResolvePreference(string value) =>
        Array.IndexOf(Themes,SeasonSkin.Canonical(value))>=0 ? SeasonSkin.Canonical(value) : Original;

    const string Previous=Key+".BeforeTet";
    static string beforeEvent;
    internal static bool Selectable(string id) => id==SeasonWorld.Tet ? TetEvent.Accessible :
        Array.IndexOf(Themes,id)>=0;

    internal static bool EnterEvent()
    {
        Ensure();
        if(!TetEvent.Accessible) return false;
        if(current==SeasonWorld.Tet) return true;
        if(!SeasonSkin.Prepare(SeasonWorld.Tet,false,out var set) || set==null) return false;
        beforeEvent=current;
        current=SeasonWorld.Tet;
        SeasonSkin.Bind(set);
        return true;
    }

    internal static void ReturnHome()
    {
        if(beforeEvent==null && (current!=SeasonWorld.Tet || TetEvent.Accessible)) return;
        string prior=beforeEvent ?? PlayerPrefs.GetString(Previous,Original);
        beforeEvent=null;
        current=ResolvePreference(prior);
        SeasonSkin.Bind(null);
    }

    // No writes on boot. GBA-05 only persisted an explicit selection.
    static void Ensure()
    {
        if(current!=null) return;
        current=Original;
        Assist=PlayerPrefs.GetInt("Adventure.ColorAssist",0)==1;
        ReadCatalog("Adventure/catalog");
        ReadCatalog("Adventure/season_slots");
        string requested=PlayerPrefs.GetString(Key,"");
        var saved=requested==SeasonWorld.Tet && PlayerPrefs.HasKey(Previous)
            ? (TetEvent.Accessible ? requested : ResolvePreference(PlayerPrefs.GetString(Previous,Original)))
            : ResolvePreference(requested);
        if(saved!=Original && VillageArt.Validate(saved) && SeasonSkin.Prepare(saved,false,out var set))
        {
            current=saved;
            SeasonSkin.Bind(set);
        }
    }

    static void ReadCatalog(string resource)
    {
        var file=Resources.Load<TextAsset>(resource);
        if(!file) return;
        foreach(string row in file.text.Split('\n'))
        {
            var parts=row.Trim().Split('=');
            if(parts.Length==2 && parts[0].Length>0 && parts[1].Length>0)
                paths[parts[0]]=parts[1];
        }
    }

    public static void ToggleAssist()
    {
        Ensure();
        Assist=!Assist;
        VillageArt.ReleaseSceneArt();
        PlayerPrefs.SetInt("Adventure.ColorAssist",Assist?1:0);
        PlayerPrefs.Save();
    }

    internal static void Select(string theme,SeasonSkin.Set set)
    {
        if(!Selectable(theme) || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="menu") return;
        current=theme;
        SeasonSkin.Bind(set);
    }
    internal static void Persist()
    {
        if(current==SeasonWorld.Tet && PlayerPrefs.GetString(Key,"")!=current)
            PlayerPrefs.SetString(Previous,ResolvePreference(PlayerPrefs.GetString(Key,Original)));
        PlayerPrefs.SetString(Key,current);
        PlayerPrefs.Save();
    }
    public static void Clear() => loaded.Clear();

    public static Sprite Optional(string slot,string theme=null)
    {
        Ensure();
        if(theme==null && SeasonSkin.Find(slot) is Sprite skin) return skin;
        if(theme==null && ThemeArt.Winter) return null;
        var target=theme??current;
        if(target==ThemeArt.Christmas) return slot=="thumbnail" ? ThemeArt.Get("bg_menu") : null;
        string key=target+":"+slot;
        if(loaded.TryGetValue(key,out var sprite) && sprite) return sprite;
        if(!paths.TryGetValue(key,out var path)) return null;
        sprite=Resources.Load<Sprite>(path);
        if(!sprite && warned.Add(key)) Debug.LogWarning("Missing theme slot "+key);
        return loaded[key]=sprite;
    }

    public static Sprite Get(string id,string theme=null)
    {
        if(string.IsNullOrEmpty(id)) return null;
        theme??=Current;
        if(theme==Original || theme==SeasonWorld.Tet || (theme=="christmas")) return null;
        string slot=id switch {
            "menu_pumpkin_village" => Screen.width>=Screen.height ? "bg_wide":"bg_menu",
            "gameplay_pumpkin_village" => Screen.width>=Screen.height ? "bg_wide":"bg_gameplay",
            "logo_ghost_bubble"=>"logo_lockup","shooter_pumpkin"=>"shooter",
            "character_boo_happy"=>"boo_happy","anchor_rail"=>"shooter_anchor_rail",
            "button_primary_orange"=>"button_primary_normal","button_secondary_purple"=>"button_secondary_normal",
            "coin_gold" or "gem_pink" or "star_gold" or "star_empty"=>"icon_"+id,
            "level_tile_available_purple"=>"level_tile_available","level_tile_locked_purple"=>"level_tile_locked",
            "panel_purple_witch"=>"panel_standard","panel_parchment_pumpkin"=>"panel_victory",
            "score_cup_pumpkin"=>"icon_trophy", _=>id
        };
        var value=Optional(slot,theme) ?? Optional(slot,"classic") ?? Optional(slot,"shared");
        if(!value && warned.Add(theme+":"+slot)) Debug.LogWarning("No themed replacement for "+slot);
        return value;
    }
}

public sealed partial class VillageScreen
{
    static void Style(Image target,string slot)
    {
        var sprite=AdventureArt.Get(slot);
        if(!sprite) return;
        target.sprite=sprite;
        target.type=sprite.border.sqrMagnitude>0 ? Image.Type.Sliced:Image.Type.Simple;
        target.preserveAspect=target.type==Image.Type.Simple;
        target.pixelsPerUnitMultiplier=Mathf.Max(1,sprite.rect.height/Mathf.Max(1,target.rectTransform.sizeDelta.y));
    }

    void AdventureHome()
    {
        hero=Band(Picture(page,"logo_wordmark",0,0,665).rectTransform,.254f);
        var mascot=Band(Picture(page,"boo_happy",0,0,295).rectTransform,.471f);
        if(!Reduced) { StartCoroutine(FloatBoo(mascot)); StartCoroutine(PopIn(hero,0)); }
        var wallet=Band(Node(page,"Wallet",0,0,760,80),.059f);
        Face("Capsule",wallet,-235,0,268,79);
        Picture(wallet,"coin_gold",-316,0,60);
        Label(wallet,Progress.Current.coins.ToString("N0"),-232,0,32,105,Gold);
        IconAction(wallet,"icon_add",-145,0,72,()=>OpenShop(true));
        Face("Capsule",wallet,29,0,238,79);
        Picture(wallet,"gem_pink",-28,0,57);
        // The menu can load before the legacy map InitScript.Awake.
        // Read the persisted counter without granting or overwriting currency.
        Label(wallet,PlayerPrefs.GetInt("Gems",5).ToString(),44,0,30,85).name="GemBalance";
        IconAction(wallet,"icon_add",105,0,72,GemHelp);
        IconAction(wallet,"icon_settings",306,0,94,Settings);
#if GB_QA05
        Band(ActionButton(page,"QA",194,0,101,QaGuide,h:78).image.rectTransform,.059f);
#endif
        bool resume=Progress.CanResume;
        Band(ActionButton(page,resume?L("Resume","Chơi tiếp"):L("Play","Chơi"),0,0,555,
            resume ? (Action)(()=>Progress.Resume()) : ()=>Go("map"),true,143,glyph:"play").image.rectTransform,.65f);
        Band(ActionButton(page,L("Modes","Chế độ chơi"),resume?143:0,0,resume?278:497,Modes,false,101).image.rectTransform,.749f);
        if(resume) Band(ActionButton(page,L("Map","Bản đồ"),-143,0,278,()=>Go("map"),false,101).image.rectTransform,.749f);
        var nav=Band(Node(page,"Navigation",0,0,782,145),.885f);
        string[] names={L("Daily","Hằng ngày"),L("Collection","Bộ sưu tập"),L("Themes","Chủ đề"),L("Shop","Cửa hàng")};
        string[] icons={"icon_daily_challenge","icon_collection","icon_theme","icon_shop"};
        Action[] actions={Daily,Collection,ThemePicker,()=>OpenShop(true)};
        for(int i=0;i<4;i++)
        {
            var b=ActionButton(nav,names[i],(i-1.5f)*188,0,180,actions[i],false,138);
            Style(b.image,"ui_card_normal");
            Picture(b.transform,icons[i],0,21,68);
            var text=Caption(b.transform);
            text.rectTransform.anchoredPosition=new Vector2(0,-35);
            text.fontSizeMax=23;
        }
    }

    System.Collections.IEnumerator FloatBoo(RectTransform target)
    {
        while(target && target.gameObject.activeInHierarchy && !Reduced)
        {
            target.anchoredPosition=new Vector2(0,Mathf.Sin(Time.unscaledTime*2.4f)*8);
            yield return null;
        }
    }

    void IconAction(Transform parent,string icon,float x,float y,float size,Action onClick)
    {
        var b=ActionButton(parent,"",x,y,size,onClick,false,size,"Round");
        b.name=icon;
        Picture(b.transform,icon,0,0,size*.65f);
    }

    void ModeHelp(ChallengeMode mode,string title)
    {
        Modal(title);
        backAction=Modes;
        var (icon,goal,fail)=mode switch {
            ChallengeMode.Rescue=>("icon_rescue",L("Free trapped ghosts.","Giải cứu ma bị nhốt."),L("Watch shots and the flame when shown.","Đừng để hết lượt hoặc tắt lửa khi có thanh lửa.")),
            ChallengeMode.Precision=>("icon_precision",L("Follow the wall cue before each shot.","Bắn theo chỉ dẫn trái, phải hoặc tự do."),L("Missed banks cost shots.","Dội sai hướng sẽ phí lượt.")),
            ChallengeMode.Boss=>("icon_boss",L("Break armor, then deplete HP.","Phá giáp rồi hạ máu trùm."),L("Beat the counterattacks before shots run out.","Coi chừng phản đòn và số lượt còn lại.")),
            ChallengeMode.Survival=>("icon_survival",L("Drop clusters to hold back the rows.","Làm rơi cụm bóng để kìm các hàng mới."),L("Cross the danger line and the run ends.","Chạm vạch nguy hiểm sẽ kết thúc lượt chơi.")),
            ChallengeMode.Endless=>("icon_wave",L("Clear each wave and earn more shots.","Vượt từng đợt để kiếm thêm lượt."),L("Watch the shot budget and danger line.","Tránh hết lượt hoặc chạm vạch nguy hiểm.")),
            ChallengeMode.TimeAttack=>("icon_time_attack",L("Clear the board.","Dọn sạch bàn."),L("Beat the countdown.","Hoàn thành trước khi hết giờ.")),
            _=>("icon_clear_all",L("Leave no bubbles behind.","Phá sạch toàn bộ bóng."),L("Finish before the last shot runs out.","Hoàn thành trước khi hết lượt."))
        };
        Picture(dialog,icon,0,215,205);
        Label(dialog,goal,0,32,36,660);
        Label(dialog,fail,0,-68,30,650,Gold);
        ActionButton(dialog,L("Back","Quay lại"),0,-334,412,Modes);
    }

    void GemHelp()
    {
        Modal(L("Gems","Ngọc"));
        backAction=Build;
        Picture(dialog,"gem_pink",0,189,164);
        Label(dialog,L("Balance • ","Số dư • ")+PlayerPrefs.GetInt("Gems",5),0,36,36,510,Gold);
        Label(dialog,L("Use gems for extra shots when offered. Gems are not sold in this shop.",
            "Dùng ngọc để thêm lượt khi có đề nghị. Cửa hàng không bán ngọc."),0,-83,28,512,Cream,148).textWrappingMode=TMPro.TextWrappingModes.Normal;
        ActionButton(dialog,L("Back","Quay lại"),0,-333,410,Build);
    }

    static int requestedLevel;
    void CampaignChoice(bool orbit,int cell)
    {
        string id=orbit?"icon_orbit":"icon_play";
        string title=orbit?"Ghost Orbit":L("Classic","Cổ điển");
        string goal=orbit?L("Free the center","Giải phóng tâm"):L("Collect stars","Thu sao");
        var source=Resources.Load<TextAsset>("Adventure/modes");
        if(!source) return;
        int first=0,last=0;
        for(int i=0;i<source.text.Length;i++)
        {
            if(source.text[i]!=(orbit?'1':'0')) continue;
            int n=i+1;
            if(first==0) first=n;
            if(n==1 || PlayerPrefsMapProgressManager.IsCompleted(n) || PlayerPrefsMapProgressManager.IsCompleted(n-1)) last=n;
        }
        if(first==0) return;
        void Open()
        {
            requestedLevel=last==0?first:last;
            Go("map");
        }
        void Help()
        {
            Modal(title);
            backAction=Modes;
            Picture(dialog,id,0,215,152);
            Label(dialog,goal,0,62,36,542,Gold);
            Label(dialog,orbit?L("Rotate the board with angled hits. Reach the center before shots run out.",
                "Bắn lệch tâm để xoay bàn. Mở đường vào tâm trước khi hết lượt."):
                L("Drop clusters to earn stars before your last shot.","Làm rơi cụm bóng để nhận sao trước khi hết lượt."),
                0,-53,29,552,Cream,142).textWrappingMode=TMPro.TextWrappingModes.Normal;
            ActionButton(dialog,L("Map","Bản đồ"),0,-211,416,Open,true);
            ActionButton(dialog,L("Back","Quay lại"),0,-335,416,Modes);
        }
        ModeCard(cell,title,goal,id,(last==0?L("Locked • ","Khóa • "):L("Level ","Màn "))+(last==0?first:last),Open,Help,last==0);
    }

    void ModeCard(int cell,string title,string goal,string icon,string progress,Action play,Action info,bool locked=false)
    {
        float x=(cell%3-1)*210, y=142-cell/3*215;
        var card=ActionButton(dialog,title,x,y,209,play,false,213);
        card.transition=Selectable.Transition.ColorTint;
        Style(card.image,cell==8?"ui_card_selected":"ui_card_normal");
        var caption=Caption(card.transform);
        caption.rectTransform.sizeDelta=new Vector2(181,37);
        caption.rectTransform.anchoredPosition=new Vector2(0,2);
        caption.fontSizeMax=28;
        Picture(card.transform,icon,-12,55,78);
        IconAction(card.transform,"icon_info",65,56,64,info);
        Label(card.transform,goal,0,-32,21,179,Cream);
        Label(card.transform,progress,0,-64,22,173,locked?Gold:Mint);
        if(locked) Picture(card.transform,"icon_lock",-70,56,44);
    }

    void ThemeStatus(bool failed)
    {
        Modal(L("Themes","Chủ đề"));
        backAction=ThemePicker;
        Picture(dialog,AdventureArt.Available ? (failed?"icon_retry":"icon_settings") : "character_boo_happy",0,205,154);
        Label(dialog,failed?L("Theme unavailable","Chủ đề chưa sẵn sàng"):L("Loading theme…","Đang tải chủ đề…"),0,35,34,558);
        if(failed) ActionButton(dialog,L("Choose again","Chọn lại"),0,-172,471,ThemePicker);
    }

    bool switching;
    System.Collections.IEnumerator ApplyTheme(string id)
    {
        if(switching || loading || scene!="menu") yield break;
        if(id==AdventureArt.Current && SeasonSkin.Active?.Preview!=true) { Build(); yield break; }
        switching=true;
        ThemeStatus(false);
        var pending=dialog;
        yield return null;
        if(!switching || !pending || pending!=dialog || loading)
        {
            switching=false;
            if(!loading && pending && pending==dialog) ThemePicker();
            yield break;
        }
        switching=false;
        if(scene!="menu" || !AdventureArt.Selectable(id) || !VillageArt.Validate(id) || !SeasonSkin.Prepare(id,false,out var candidate))
        {
            ThemeStatus(true);
            yield break;
        }
        if(frame) Destroy(frame);
        frame=null;
        var old=AdventureArt.Current;
        var previous=SeasonSkin.Active;
        try
        {
            AdventureFx.ResetPool();
            AdventureArt.Select(id,candidate);
            background.sprite=VillageArt.Load("menu_pumpkin_village");
            Layout(Screen.safeArea,new Vector2(Screen.width,Screen.height));
            Build();
            AdventureArt.Persist();
        }
        catch(Exception error)
        {
            Debug.LogWarning("Theme rollback "+error.GetType().Name);
            AdventureArt.Select(old,previous);
            background.sprite=VillageArt.Load("menu_pumpkin_village");
            Layout(Screen.safeArea,new Vector2(Screen.width,Screen.height));
            Build();
            ThemeStatus(true);
            yield break;
        }
        if(AdventureArt.Available) AdventureFx.Accent("season_transition",Vector2.zero);
        else AdventureFx.ResetPool();
        yield return Resources.UnloadUnusedAssets();
#if GB_QA05
        if(this) Debug.Log($"GB06_APPLY {AdventureArt.Current} materials={Resources.FindObjectsOfTypeAll<Material>().Length} textures={Resources.FindObjectsOfTypeAll<Texture2D>().Length} buttons={GetComponentsInChildren<UnityEngine.UI.Button>().Length}");
#endif
    }

    void ThemePicker()
    {
        if(scene!="menu") return;
        Modal(L("Themes","Chủ đề"));
        backAction=Build;
        void ThemeRow(string id,string title,string detail,Sprite icon,int position,Action open)
        {
            var row=ActionButton(dialog,title,0,244-position*166,606,open,
                id==AdventureArt.Current,148);
            var badge=Node(row.transform,"Theme icon",-191,0,112,112).gameObject.AddComponent<Image>();
            badge.sprite=icon;
            badge.preserveAspect=true;
            badge.raycastTarget=false;
            badge.enabled=icon!=null;
            var name=Caption(row.transform);
            name.fontSize=name.fontSizeMax=37;
            name.rectTransform.anchoredPosition=new Vector2(57,23);
            name.rectTransform.sizeDelta=new Vector2(357,55);
            Label(row.transform,detail,57,-24,26,361,Cream);
        }

        for(int n=0;n<AdventureArt.Themes.Length;n++)
        {
            var id=AdventureArt.Themes[n];
            bool original=id==AdventureArt.Original;
            ThemeRow(id,original?"Original":L("Christmas","Giáng sinh"),
                id==AdventureArt.Current?L("Selected","Đang dùng"):L("Apply","Áp dụng"),
                original?VillageArt.Legacy("character_boo_happy"):ThemeArt.Get("boo"),
                n,()=>StartCoroutine(ApplyTheme(id)));
        }
        if(TetEvent.Installed)
        {
            Action shop=null;
            SeasonShop(ref shop);
            bool locked=!TetEvent.Accessible;
            string detail=locked ? (shop!=null ? L("Buy or restore","Mua hoặc khôi phục") : L("View event","Xem sự kiện")) :
                AdventureArt.Current==SeasonWorld.Tet ? L("Selected • Open","Đang dùng • Vào chơi") :
                TetEvent.Library.Owns(SeasonWorld.Spring) ? L("Owned • Open","Đã mua • Vào chơi") :
                L("Free this season","Miễn phí trong mùa");
            ThemeRow(SeasonWorld.Tet,"Tết 2027",detail,FestivalSprite("boo_wave"),
                AdventureArt.Themes.Length,()=>{ if(locked && shop!=null) shop(); else TetHub(); });
        }
        if(ThemeArt.Winter)
            Label(dialog,L("Christmas bubbles already have symbols","Bóng Giáng sinh đã có sẵn ký hiệu"),0,-264,28,568,Gold);
        else
        {
            ActionButton(dialog,L("Color assist","Ký hiệu màu")+(AdventureArt.Assist?L(" • On"," • Bật"):L(" • Off"," • Tắt")),0,-225,532,()=>{
                AdventureArt.ToggleAssist();
                ThemePicker();
            });
            Label(dialog,L("Adds a different symbol to each color","Thêm ký hiệu riêng cho từng màu bóng"),0,-308,26,558);
        }
        ActionButton(dialog,L("Back","Quay lại"),0,-411,420,Build);
    }

    [Serializable] class Journey {public Module[] scenes;}
    [Serializable] class Module {public Point[] levels;}
    [Serializable] class Point {public int x,y,level_id;}
    static float lastJourney=-1;
    static int lastFrontier;
    int revealLevel;
    void LockedLevel(int id)
    {
        Modal(L("Locked","Chưa mở"));
        Picture(dialog,"icon_lock",0,186,133);
        Label(dialog,L("Complete level ","Hoàn thành màn ")+(id-1)+L(" to open "," để mở ")+id,0,16,29,560);
        ActionButton(dialog,L("Back","Quay lại"),0,-228,405,()=>ResetPanel(ref dialog));
        backAction=()=>ResetPanel(ref dialog);
    }
    System.Collections.IEnumerator Beacon(RectTransform target)
    {
        while(target && !Reduced)
        {
            target.localScale=Vector3.one*(1+.055f*Mathf.Sin(Time.unscaledTime*4));
            yield return null;
        }
        if(target) target.localScale=Vector3.one;
    }
    readonly Dictionary<int,RectTransform> visibleModules=new();
    RectTransform route;
    float journeyHeight;
    void ResizeJourney()
    {
        if(!route) return;
        float height=root.sizeDelta.y-260;
        if(Mathf.Abs(journeyHeight-height)<.01f) return;
        var view=(RectTransform)route.parent;
        bool bottom=lastJourney>=24000-journeyHeight-1;
        view.sizeDelta=new Vector2(800,height);
        journeyHeight=height;
        route.anchoredPosition=new Vector2(0,bottom?24000-height:Mathf.Clamp(lastJourney,0,24000-height));
        RefreshRoute(height);
    }
    Journey world;
    int frontier;
#if UNITY_EDITOR
    public bool ValidateJourney()
    {
        if(!route || world.scenes.Length!=10 || visibleModules.Count==0) return false;
        int expected=1;
        foreach(var m in world.scenes)
        {
            if(m.levels.Length!=15) return false;
            foreach(var pt in m.levels)
                if(pt.level_id!=expected++ || pt.x<70 || pt.x>730 || pt.y<65 || pt.y>2335 ||
                    !Resources.Load<TextAsset>("Levels/"+pt.level_id)) return false;
        }
        return expected==151;
    }
#endif
    void JourneyMap()
    {
        world=JsonUtility.FromJson<Journey>(Resources.Load<TextAsset>("Adventure/CAMPAIGN_MAP").text);
        frontier=1;
        while(frontier<LevelData.CampaignLength && PlayerPrefsMapProgressManager.IsCompleted(frontier)) frontier++;
        revealLevel=lastFrontier>0 && frontier>lastFrontier ? frontier : 0;
        if(frontier!=lastFrontier) lastJourney=-1;
        lastFrontier=frontier;
        visibleModules.Clear();
        float height=journeyHeight=root.sizeDelta.y-260;
        var viewport=Node(page,"Journey",0,0,800,height);
        viewport.gameObject.AddComponent<RectMask2D>();
        var surface=viewport.gameObject.AddComponent<Image>();
        surface.color=Color.clear;
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();
        route=Node(viewport,"Route",0,0,800,24000);
        route.anchorMin=route.anchorMax=route.pivot=new Vector2(.5f,1);
        scroll.content=route;
        scroll.viewport=viewport;
        scroll.horizontal=false;
        scroll.movementType=ScrollRect.MovementType.Clamped;
        if(requestedLevel>0 && requestedLevel<=LevelData.CampaignLength)
        {
            int jump=(requestedLevel-1)/15;
            lastJourney=(9-jump)*2400+world.scenes[jump].levels[(requestedLevel-1)%15].y-height/2;
            if(lastJourney<0) lastJourney=0;
        }
        requestedLevel=0;
        int module=(frontier-1)/15;
        float focus=(9-module)*2400+world.scenes[module].levels[(frontier-1)%15].y;
        route.anchoredPosition=new Vector2(0,Mathf.Clamp(lastJourney<0?focus-height/2:lastJourney,0,24000-height));
        RefreshRoute(height);
        scroll.onValueChanged.AddListener(_=>RefreshRoute(journeyHeight));
        var top=Band(Node(page,"Header",0,0,800,120),.05f);
        Face("Capsule",top,0,0,650,105);
        Label(top,L("Adventure Map","Bản đồ Phiêu lưu"),0,0,40,535,Gold);
        var nav=Band(Node(page,"Nav",0,0,800,105),.95f);
        ActionButton(nav,L("Home","Trang chủ"),-253,0,235,()=>Go("menu"),glyph:"home");
        ActionButton(nav,L("Chapters","Chương"),0,0,251,()=>ChaptersDialog(scroll,journeyHeight),glyph:"arrow_right");
        ActionButton(nav,L("Current","Hiện tại"),253,0,235,()=>{scroll.StopMovement();route.anchoredPosition=new Vector2(0,Mathf.Clamp(focus-journeyHeight/2,0,24000-journeyHeight));});
    }

    void ChaptersDialog(ScrollRect scroll,float height)
    {
        Modal(L("Chapters","Chương"));
        backAction=()=>ResetPanel(ref dialog);
        for(int i=0;i<10;i++)
        {
            int index=i;
            int earned=0;
            for(int j=1;j<=15;j++) earned+=Stars(i*15+j);
            var b=ActionButton(dialog,(i+1)+". "+Chapters[i]+"\n"+earned+" / 45",i%2==0?-168:168,300-i/2*148,322,()=>{
                ResetPanel(ref dialog);
                scroll.StopMovement();
                route.anchoredPosition=new Vector2(0,Mathf.Clamp((9-index)*2400+2100-height/2,0,24000-height));
            },false,136);
            Style(b.image,"ui_card_normal");
            Caption(b.transform).fontSizeMax=26;
            if(i*15+1>frontier) Picture(b.transform,"icon_lock",127,34,42);
        }
        ActionButton(dialog,L("Back","Quay lại"),0,-426,325,backAction);
    }

    void RefreshRoute(float height)
    {
        lastJourney=route.anchoredPosition.y;
        for(int i=0;i<10;i++)
        {
            float top=(9-i)*2400;
            bool show=top<lastJourney+height+80 && top+2400>lastJourney-80;
            if(!show)
            {
                if(visibleModules.Remove(i,out var old)) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
                continue;
            }
            if(visibleModules.ContainsKey(i)) continue;
            var module=visibleModules[i]=Node(route,"Chapter "+(i+1),0,10800-top,800,2400);
            for(int layer=0;layer<2;layer++)
                for(int t=0;t<3;t++) Picture(module,(layer==0?"map_landscape_":"map_route_")+t,0,800-t*800,800);
            foreach(var point in world.scenes[i].levels)
            {
                int n=point.level_id;
                bool done=PlayerPrefsMapProgressManager.IsCompleted(n);
                bool available=n<=LevelData.CampaignLength && (done || n==1 || PlayerPrefsMapProgressManager.IsCompleted(n-1));
                var b=ActionButton(module,n.ToString(),point.x-400,1200-point.y,140,()=>{
                    if(available) Launch(n); else LockedLevel(n);
                },false,130,"Tile");
                Style(b.image,"map_node_"+(done?"cleared":!available?"locked":n==frontier?"current":"open"));
                Caption(b.transform).rectTransform.anchoredPosition=new Vector2(0,6);
                if(!available) Picture(b.transform,"icon_lock",45,-15,43);
                for(int j=0;j<Stars(n);j++)
                {
                    var star=Picture(b.transform,"icon_star_gold",(j-1)*32,-40,36);
                    if(n==revealLevel-1 && !Reduced) StartCoroutine(PopIn(star.rectTransform,.12f*j));
                }
                if(n==frontier&&!done)
                {
                    var marker=Picture(b.transform,"boo_happy",point.x>610?-77:77,53,104);
                    if(!Reduced) StartCoroutine(Beacon(marker.rectTransform));
                    if(n==revealLevel && !Reduced) StartCoroutine(PopIn(b.image.rectTransform,0));
                }
            }
        }
        foreach(var pair in visibleModules)
        {
            float start=(9-pair.Key)*2400-lastJourney;
            int index=6; // Three landscape sections and three route sections.
            foreach(var point in world.scenes[pair.Key].levels)
            {
                float center=start+point.y;
                var tile=pair.Value.GetChild(index++).gameObject;
                bool keep=center>=-64 && center<=height+64;
                if(keep!=tile.activeSelf) tile.SetActive(keep);
            }
        }
    }
}

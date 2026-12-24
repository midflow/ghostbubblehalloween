using TMPro;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using InitScriptName;
using GhostBubble;
using Assets.Plugins.SmartLevelsMap.Scripts;
using UiButton = UnityEngine.UI.Button;

// Presentation is built over the existing serialized callbacks and world-space launcher.
[DefaultExecutionOrder(200)]
public sealed partial class VillageScreen : MonoBehaviour
{
    static readonly Color Gold = new(1f,.78f,.24f);
    static readonly Color Mint = new(.29f,.95f,.77f);
    static readonly Color Cream = new(1f,.95f,.84f);
    static readonly string[] Companions = {"Boo","Luna","Pumpkin Jack","Ember","Frosty","Shadow"};
    static readonly string[] Chapters = {"Pumpkin Village","Moonlight Forest","Ghost Mansion","Witch's Candleworks","Stone Graveyard","Haunted Clocktower","Forbidden Library","Frozen Hollow","Midnight Carnival","Shadow Kingdom"};
    static bool Vietnamese => PlayerPrefs.GetInt("Language") == 1;
    static string L(string en, string vi) => Vietnamese ? vi : en;
    static bool Reduced => PlayerPrefs.GetInt("ReducedMotion") == 1;
    RectTransform root, page, dialog;
    static TMP_FontAsset font;
    static Material shadow;
    readonly System.Collections.Generic.List<RectTransform> tiles = new();
    RectTransform hero;
    int initialCoins, initialGems;
    bool replayingClear;
    TextMeshProUGUI lives;
    int previousLives;
    SpriteRenderer night;
    Canvas canvas;
    Camera cam;
    mainscript game;
    AnimationManager settings;
    int chapter;
    bool loading;
    string scene;
    Image background;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        Application.targetFrameRate = 60;
        // Device-local preference. Apply once before the camera and UI lay out.
        int cap = PlayerPrefs.GetInt("RenderWidth",0);
#if (DEVELOPMENT_BUILD || GB_RELEASE_PROBE)
        // Explicit probes override the preference without persisting it.
        var args = Environment.GetCommandLineArgs();
        traceMemory = Array.IndexOf(args, "-qaMemory") >= 0;
        if (Array.IndexOf(args, "-qaRender720") >= 0) cap=720;
        else if (Array.IndexOf(args, "-qaRender900") >= 0) cap=900;
        else if (Array.IndexOf(args, "-qaRenderNative") >= 0) cap=0;
#endif
        var size = ProbeSize(Screen.width, Screen.height, cap);
        if (size.x != Screen.width)
            Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
#endif
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    static void Install(Scene scene, LoadSceneMode mode)
    {
        if(scene.name=="menu") AdventureArt.ReturnHome();
        if ((scene.name is "menu" or "map" or "game") && VillageArt.Load("shooter_pumpkin") &&
            (scene.name != "menu" || VillageArt.Load("logo_ghost_bubble")) && VillageArt.Load("button_primary_orange"))
            GameObject.Find("Canvas").AddComponent<VillageScreen>();
    }

    void Start()
    {
        ApplyAudio();
        scene = gameObject.scene.name;
        cam = Camera.main;
        canvas = GetComponent<Canvas>();
        if (!font)
        {
            font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("Village/BeVietnamPro-ExtraBold"));
            shadow = new Material(font.material);
            shadow.SetColor(ShaderUtilities.ID_OutlineColor, new Color(.16f,.025f,.24f));
            shadow.SetFloat(ShaderUtilities.ID_OutlineWidth,.18f);
            shadow.EnableKeyword("OUTLINE_ON");
            shadow.EnableKeyword("UNDERLAY_ON");
            shadow.SetColor(ShaderUtilities.ID_UnderlayColor,new Color(.11f,.015f,.19f,.9f));
            shadow.SetFloat(ShaderUtilities.ID_UnderlayOffsetY,-.65f);
            shadow.SetFloat(ShaderUtilities.ID_UnderlayDilate,.22f);
        }
        settings = transform.Find("MenuSettings")?.GetComponent<AnimationManager>();
        foreach (Transform child in transform)
        {
            if (child.name == "Swap reserve bubble") continue;
            Hide(child.gameObject);
        }
        root = Node(transform, "Village", 0, 0, 800, 1280);
        if(scene=="menu" || AdventureArt.Available) AdventureFx.Mount(root,cam);
        if (scene == "game")
        {
            game = mainscript.Instance;
            initialCoins = Progress.Current.coins;
            int index=game.currentLevel-1;
            replayingClear=!ChallengeRun.Active && (uint)index<Progress.Current.cleared.Length && Progress.Current.cleared[index];
            initialGems = InitScript.Gems;
            InstallStage();
        }
        else
        {
            background = Picture(root, "menu_pumpkin_village",0,0,900);
            background.raycastTarget = true;
        }
        Layout(Screen.safeArea, new Vector2(Screen.width,Screen.height));
        chapter = Mathf.Clamp((PlayerPrefs.GetInt("OpenLevel",1)-1)/15,0,(LevelData.CampaignLength-1)/15);
        Build();
        if(scene=="menu" && pendingSeal>0)
        {
            int id=pendingSeal;
            pendingSeal=0;
            PlayTet(id);
            return;
        }
        if(scene=="menu" && !Application.isBatchMode && TetEvent.Accessible && !TetEvent.Record.invited)
            TetInvitation();
#if GB_QA05
        if(scene=="menu" && CupProbe.Stage>0) StartCoroutine(InspectStage());
        if(scene=="map" && qaTarget>0) StartCoroutine(StartQaLevel());
#endif
    }

    static void Hide(GameObject target)
    {
        if (!target.TryGetComponent<CanvasGroup>(out var group)) group = target.AddComponent<CanvasGroup>();
        group.alpha = 0;
        group.blocksRaycasts = false;
    }

    public void Layout(Rect safe, Vector2 screen)
    {
        if (!root || canvas.scaleFactor <= 0) return;
        float scale = canvas.scaleFactor;
        root.anchoredPosition = (safe.center - screen/2) / scale;
        root.sizeDelta = new Vector2(800,safe.height/scale);
        ScaleArt();
        ResizeJourney();
        if (background)
        {
            float ratio = background.sprite.rect.width / background.sprite.rect.height;
            float h = Mathf.Max(screen.y, screen.x / ratio) / scale;
            background.rectTransform.sizeDelta = new Vector2(h * ratio,h);
            background.rectTransform.anchoredPosition = -root.anchoredPosition;
        }
        if (night)
        {
            var size = night.sprite.bounds.size;
            float cover = 2 * cam.orthographicSize * Mathf.Max(cam.aspect/size.x,1/size.y);
            night.transform.localScale = Vector3.one * cover;
            if(seasonGround)
            {
                var ground=seasonGround.sprite.bounds.size;
                float span=2*cam.orthographicSize;
                float width=Mathf.Max(span*cam.aspect,span*.32f*ground.x/ground.y);
                seasonGround.transform.localScale=Vector3.one*(width/ground.x);
                seasonGround.transform.position=new Vector3(cam.transform.position.x,cam.transform.position.y-span*.5f,night.transform.position.z);
            }
        }
    }

    void ScaleArt()
    {
        float factor = root.rect.height / 1400f;
        if (hero) hero.localScale = Vector3.one * Mathf.Min(.99f,factor*1.12f);
        foreach (var tile in tiles)
            tile.localScale = Vector3.one * Mathf.Clamp(factor,.94f,1.24f);
    }

    static RectTransform Node(Transform parent, string id, float x, float y, float width, float height)
    {
        var rt = (RectTransform)new GameObject(id, typeof(RectTransform)).transform;
        rt.SetParent(parent,false);
        rt.sizeDelta = new Vector2(width,height);
        rt.anchoredPosition = new Vector2(x,y);
        return rt;
    }

    Image SpellPicture(Transform parent,string id,float x,float y,float size)
    {
        var image = Picture(parent,id,x,y,size);
        image.sprite = ThemeArt.Spell(id);
        image.enabled = image.sprite != null;
        return image;
    }

    Image Picture(Transform parent,string id,float x,float y,float size)
    {
        var img = Node(parent,id,x,y,size,size).gameObject.AddComponent<Image>();
        img.sprite = VillageArt.Load(id);
        img.enabled = img.sprite != null;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    static RectTransform Control(string type,Transform parent,float x,float y,float width,float height)
    {
        var prefab = Resources.Load<GameObject>("GlossyControls/" + type);
        var rect = (RectTransform)Instantiate(prefab,parent,false).transform;
        rect.name = type;
        rect.sizeDelta = new Vector2(width,height);
        rect.anchoredPosition = new Vector2(x,y);
        return rect;
    }

    // Only the narrow uniform middle of buttons and capsules may extend horizontally.
    Sprite originalCapsule, winterSwap, winterChip;
    Image Face(string type,Transform parent,float x,float y,float w,float h)
    {
        var image = Control(type,parent,x,y,w,h).GetComponent<Image>();
        if(AdventureArt.Available)
        {
            string slot=type switch {
                "Primary"=>"button_primary_normal","Secondary"=>"button_secondary_normal",
                "Round"=>"button_icon_only_round_normal","Capsule"=>"ui_resource_chip",
                "Tile"=>"level_tile_gold","Parchment"=>"panel_victory","Ribbon"=>"ribbon_purple",_=>null
            };
            Style(image,slot);
            if(slot!=null && slot.EndsWith("_normal") && image.TryGetComponent<UiButton>(out var button))
            {
                string prefix=slot.Substring(0,slot.Length-6);
                button.transition=Selectable.Transition.SpriteSwap;
                button.spriteState=new SpriteState { pressedSprite=AdventureArt.Get(prefix+"pressed"),
                    disabledSprite=AdventureArt.Get(prefix+"disabled") };
            }
            return image;
        }
        if(ThemeArt.Winter)
        {
            string slot=type switch {
                "Secondary"=>"button_blue",
                "Round"=>"round_red", "Ribbon"=>"ribbon_red", "Parchment"=>"panel_cream", _=>null
            };
            if(slot!=null) image.sprite=ThemeArt.Get(slot);
            if(type=="Capsule")
            {
                bool swap=parent.name=="Swap reserve bubble";
                ref Sprite chip=ref (swap ? ref winterSwap : ref winterChip);
                if(!chip)
                {
                    var art=ThemeArt.Get(swap?"capsule_red":"capsule_blue");
                    chip=Sprite.Create(art.texture,art.rect,Vector2.one*.5f,art.pixelsPerUnit,0,SpriteMeshType.FullRect,new Vector4(90,0,90,0));
                }
                image.sprite=chip;
            }
        }
        var sprite = image.sprite;
        // ART03 shares the texture but imports its border as zero. Restore the
        // Production 11 slice for this view only, without changing shared metadata.
        if(type=="Capsule" && sprite && sprite.border==Vector4.zero)
        {
            if(!originalCapsule)
                originalCapsule=Sprite.Create(sprite.texture,sprite.rect,new Vector2(.5f,.5f),
                    sprite.pixelsPerUnit,0,SpriteMeshType.FullRect,new Vector4(90,0,90,0));
            image.sprite=sprite=originalCapsule;
        }
        if (sprite.border.x > 0 && w / h > sprite.rect.width / sprite.rect.height)
        {
            image.preserveAspect = false;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = sprite.rect.height/h;
        }
        if(AdventureArt.Current==SeasonWorld.Tet || parent.name=="Festival")
            image.color=type switch {
                "Primary" or "Ribbon"=>new Color(1f,.48f,.41f),
                "Secondary" or "Round"=>new Color(.54f,1f,.82f),
                "Capsule"=>new Color(1f,.78f,.73f), _=>image.color };
        return image;
    }

    static Image Dim(Transform parent)
    {
        var shade = Node(parent,"Dim gameplay",0,0,4096,4096).gameObject.AddComponent<Image>();
        shade.color = new Color(.025f,.009f,.082f,.75f);
        shade.raycastTarget = true;
        return shade;
    }

    static TextMeshProUGUI Label(Transform parent,string value,float x,float y,int size,float width=660,
        Color? color=null,float height=0,bool outlined=true)
    {
        var label = Control("Label",parent,x,y,width,height>0 ? height : size*1.55f).GetComponent<TextMeshProUGUI>();
        label.font = font;
        if (outlined) label.fontSharedMaterial = shadow;
        label.fontSizeMin = Mathf.Min(15,size);
        label.fontSizeMax = size;
        label.fontSize = size;
        label.text = value;
        label.color = color ?? Cream;
        return label;
    }

    static TextMeshProUGUI Caption(Transform parent) => parent.GetComponentInChildren<TextMeshProUGUI>();

    UiButton ActionButton(Transform parent,string caption,float x,float y,float width,Action click,
        bool primary=false,float h=104,string skin=null,string glyph=null,bool enabled=true)
    {
        var face = Face(skin ?? (primary ? "Primary" : "Secondary"),parent,x,y,width,h);
        if(ThemeArt.Winter && parent==page &&
            (caption==L("Themes","Chủ đề") || caption==L("Shop","Cửa hàng")))
            face.sprite=ThemeArt.Get("button_red");
        var b = face.GetComponent<UiButton>();
        face.name = caption;
        b.onClick.AddListener(() => {
            if (loading) return;
            DrawLine.CancelAim();
            if (SoundBase.Instance) SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot(SoundBase.Instance.click,.5f);
#if (DEVELOPMENT_BUILD || GB_RELEASE_PROBE)
            Debug.Log($"GB_TAP scene={scene} label={caption} paused={Time.timeScale==0}");
#endif
            click();
        });
        b.interactable = enabled;
        float reserve = 0;
        if (glyph != null)
        {
            bool single = skin == "Round";
            float size = single ? h*.56f : Mathf.Min(width*.19f,h*.49f);
            reserve = size + 6;
            if (Glyph(face.transform,glyph,single ? 0 : -width*.36f+size/2,size,enabled))
            {
                if (single) return b;
            }
            else reserve = 0;
        }
        Label(face.transform,caption,reserve/2,3,primary ? 54 : 36,width*.79f-reserve);
        return b;
    }

    static RectTransform Band(RectTransform rect,float fromTop)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f,1-fromTop);
        return rect;
    }

    static bool Glyph(Transform host,string id,float x,float size,bool enabled=true)
    {
        string key="glyph_"+id+(enabled ? "_normal" : "_disabled");
        var sprite = AdventureArt.Get(key) ?? Resources.Load<Sprite>("GlossyV03/"+key);
        if (!sprite) return false;
        var image = Control("Glyph",host,x,1,size,size).GetComponent<Image>();
        image.name = sprite.name;
        image.sprite = sprite;
        return true;
    }

    void ResetPanel(ref RectTransform panel)
    {
        if (!panel) return;
        panel.gameObject.SetActive(false);
        Destroy(panel.gameObject);
        panel = null;
    }

    void Build()
    {
        HideBanner();
        tiles.Clear();
        ResetPanel(ref page);
        ResetPanel(ref dialog);
        page = Node(root,"Page",0,0,0,0);
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        if (game) { Hud(); return; }
        if (scene == "map")
        {
            if(AdventureArt.Available && LevelData.CampaignLength==150) JourneyMap();
            else Map();
            return;
        }
        if(AdventureArt.Available) { AdventureHome(); return; }

        if(AdventureArt.Current==SeasonWorld.Tet)
        {
            // Ink occupies 617 of 1280 px. Scale uniformly and keep the transparent margins.
            hero=Band(FestivalLayer(page,"wordmark",0,0,964,386).rectTransform,.256f);
            Band(FestivalLayer(page,"boo_wave",-277,0,158,158).rectTransform,.414f);
            Band(Label(page,L("Spring of Fortune","Xuân Phú Quý"),0,0,48,531,Gold).rectTransform,.451f);
        }
        else hero = Band(Picture(page,"logo_ghost_bubble",0,0,742).rectTransform,.306f);
        ScaleArt();
        Band(ActionButton(page,L("Themes","Chủ đề"),-208,0,284,ThemePicker).image.rectTransform,.068f);
#if GB_QA05
        Band(ActionButton(page,"QA",0,0,114,QaGuide,h:83).image.rectTransform,.068f);
#endif
        var shop=ActionButton(page,L("Shop","Cửa hàng"),208,0,284,()=>OpenShop(true));
        Band((RectTransform)shop.transform,.068f);
        Picture(shop.transform,"coin_gold",-88,0,51);
        Caption(shop.transform).rectTransform.anchoredPosition=new Vector2(20,3);
        Caption(shop.transform).rectTransform.sizeDelta=new Vector2(158,65);
        if(TetEvent.Installed)
            Band(ActionButton(page,L("Tết • Spring festival","Tết • Hội xuân"),0,0,476,TetHub,h:104).image.rectTransform,.527f);
        var play = ActionButton(page,L("Play","Chơi"),0,0,520,()=>Go("map"),true,170,glyph:"play");
        Band((RectTransform)play.transform,.648f);
        bool resume = Progress.CanResume;
        if (resume)
            Band((RectTransform)ActionButton(page,L("Resume","Chơi tiếp"),-175,0,333,()=>Progress.Resume(),false,124).transform,.773f);
        Band((RectTransform)ActionButton(page,L("Modes","Chế độ"),resume ? 175 : 0,0,resume ? 333 : 412,Modes,false,124,glyph:"gamepad").transform,.773f);
        Band((RectTransform)ActionButton(page,L("Settings","Cài đặt"),-174,0,336,Settings,false,116,glyph:"settings").transform,.893f);
        Band((RectTransform)ActionButton(page,L("Collection","Bộ sưu tập"),174,0,336,Collection,false,116,glyph:"book").transform,.893f);
    }

    string[] ModeNames() => new[] { L("Ghost Rescue","Cứu ma"), L("Precision Puzzle","Chính xác"),
            L("Boss Battle","Đấu trùm"), L("Wave Run","Theo đợt"), L("Time Attack","Đua giờ"),
            L("Clear All","Dọn sạch"), L("Survival","Sinh tồn") };

    void Modes()
    {
        Modal(L("Modes","Chế độ"));
        var names=ModeNames();
        string[] icons = { Boo,"star_gold","special_pumpkin_bomb","special_thunder_spell",
            "special_witch_rocket","special_rainbow_orb","special_inferno_ball" };
        if(AdventureArt.Available) icons=new[]{"icon_rescue","icon_precision","icon_boss","icon_wave","icon_time_attack","icon_clear_all","icon_survival"};
        var saved = Progress.Current.pressureSession;
        if (Progress.ValidPressure(saved))
        {
            string detail = names[saved.mode-1];
            if (saved.mode!=(int)ChallengeMode.Survival) detail+=" "+saved.stageId;
            var resume=ActionButton(dialog,L("Resume","Tiếp tục")+" • "+detail,0,300,566,()=>{
                ChallengeRun.Begin((ChallengeMode)saved.mode,saved.stageId,saved);
                Go("game");
            },true,90,glyph:"play");
            Caption(resume.transform).fontSizeMax=30;
        }
        else Label(dialog,L("Choose a challenge","Chọn thử thách"),0,301,31,540,Gold);

        bool grid=AdventureArt.Available && LevelData.CampaignLength==150;
        if(grid)
        {
            CampaignChoice(false,0);
            CampaignChoice(true,1);
        }
        var waveSave=Progress.Current.waveSession;
        bool resumeWave=Progress.ValidWave(waveSave);
        for (int i=0;i<names.Length;i++)
        {
            var mode=(ChallengeMode)(i+1);
            string title=names[i];
            bool survival=mode==ChallengeMode.Survival;
            bool infinite=mode==ChallengeMode.Endless || survival;
            int best=survival ? Progress.Current.survivalWave : Progress.Current.endlessWave;
            string count=infinite ? "∞ • "+best : ChallengeRun.Unlocked(mode)+"/"+ChallengeRules.Count(mode);
            string detail=infinite ? L("Best wave ","Kỷ lục ")+best : L("Level ","Màn ")+count;
            if (mode==ChallengeMode.Endless && resumeWave)
                detail=L("Resume • ","Tiếp tục • ")+waveSave.stageId;
            void PlayMode()
            {
                if (mode==ChallengeMode.Endless && resumeWave) WaveChoice(waveSave);
                else if (infinite) RequestMode(mode,1,Modes);
                else ChooseStage(mode,title,ChallengeRun.Unlocked(mode));
            }
            if(grid)
            {
                string goal=mode switch {
                    ChallengeMode.Rescue=>L("Free ghosts","Cứu ma bị nhốt"),
                    ChallengeMode.Precision=>L("Bank shots","Dội tường"),
                    ChallengeMode.Boss=>L("Break armor","Phá giáp"),
                    ChallengeMode.Endless=>L("Beat waves","Vượt từng đợt"),
                    ChallengeMode.TimeAttack=>L("Beat the clock","Đua với giờ"),
                    ChallengeMode.ClearAll=>L("Empty board","Xóa hết bóng"),
                    _=>L("Hold the line","Giữ vạch đỏ")
                };
                ModeCard(i+2,title,goal,icons[i],detail,PlayMode,()=>ModeHelp(mode,title));
                continue;
            }
            var tile=ActionButton(dialog,i<4 ? title+" • "+count : title,survival ? 0 : i%2==0 ? -157 : 157,
                survival ? -208 : 176-126*(i/2),survival ? 560 : 304,PlayMode,survival,120);
            Picture(tile.transform,icons[i],survival ? -166 : -96,0,survival ? 88 : 61);
            var name=Caption(tile.transform);
            name.text=title;
            name.rectTransform.sizeDelta=new Vector2(survival ? 320 : 189,42);
            name.rectTransform.anchoredPosition=new Vector2(26,18);
            name.fontSize=name.fontSizeMax=survival ? 35 : 27;
            Label(tile.transform,detail,26,-17,23,survival ? 324 : 182,Gold);
        }
        ActionButton(dialog,L("Back","Quay lại"),0,grid?-433:-376,334,Build,false,grid?85:98,glyph:"arrow_left");
    }

    void WaveChoice(Checkpoint saved)
    {
        Modal(L("Wave Run","Theo đợt"));
        backAction=Modes;
        Label(dialog,L("Wave ","Đợt ")+saved.stageId+"   •   "+saved.shots+L(" shots left"," lượt còn lại"),0,254,34,515,Gold);
        Label(dialog,L("Score ","Điểm ")+(saved.carriedScore+saved.score).ToString("N0"),0,180,32,515);
        ActionButton(dialog,L("Resume","Tiếp tục"),0,60,484,()=>{
            ChallengeRun.Begin(ChallengeMode.Endless,saved.stageId,saved);
            Go("game");
        },true,glyph:"play");
        Label(dialog,L("A new run replaces this save.","Ván mới sẽ thay thế ván đã lưu."),0,-47,26,552);
        ActionButton(dialog,L("Start over","Chơi từ đầu"),0,-147,484,()=>StartMode(ChallengeMode.Endless),glyph:"retry");
        ActionButton(dialog,L("Back","Quay lại"),0,-302,380,Modes);
    }

    void ChooseStage(ChallengeMode mode,string title,int stage)
    {
        Modal(title);
        backAction = Modes;
        int max = ChallengeRun.Unlocked(mode);
        int offset = (stage-1)/10*10;
        int count = ChallengeRules.Count(mode);
        var profile = Progress.Current;
        int key = Profile.Slot(mode,stage);
        Label(dialog,L("Best  ","Kỷ lục  ")+profile.modeScores[key]+L("     Stars  ","     Sao  ")+profile.modeStars[key]+"/3",0,290,27,536,Gold);
        for (int n=0;n<10 && offset+n<count;n++)
        {
            int id=offset+n+1;
            int stars=profile.modeStars[Profile.Slot(mode,id)];
            var tile=ActionButton(dialog,id.ToString(),(n%5-2)*115,178-n/5*112,106,
                ()=>ChooseStage(mode,title,id),id==stage,103,skin:"Round",enabled:id<=max);
            var number = Caption(tile.transform);
            if (id>max)
            {
                tile.image.sprite=VillageArt.Load("level_tile_locked_purple");
                if(AdventureArt.Available)
                {
                    tile.transition=Selectable.Transition.None;
                    tile.image.overrideSprite=null;
                    Picture(tile.transform,"icon_lock",0,-16,38);
                    number.rectTransform.anchoredPosition=new Vector2(0,18);
                    number.fontSizeMax=28;
                    continue;
                }
                tile.image.color=new Color(.78f,.72f,.88f);
                number.rectTransform.sizeDelta=new Vector2(55,40);
                number.rectTransform.anchoredPosition=new Vector2(-25,28);
                number.fontSize=number.fontSizeMax=22;
                continue;
            }
            if (id==max && stars==0) tile.image.sprite=VillageArt.Load("level_tile_available_purple");
            number.color = id==stage ? Gold : Cream;
            number.fontSize = number.fontSizeMax = 38;
            if (stars>0)
                for (int j=0;j<stars;j++) Picture(tile.transform,"star_gold",(j-(stars-1)*.5f)*22,-33,24);
        }
        ActionButton(dialog,L("Play ","Chơi ")+stage,0,-87,490,()=>RequestMode(mode,stage,()=>ChooseStage(mode,title,stage)),true,glyph:"play");
        ActionButton(dialog,"‹",-225,-228,102,()=>ChooseStage(mode,title,offset),h:102,skin:"Round",glyph:"arrow_left",enabled:offset>0);
        Label(dialog,(offset+1)+" – "+Math.Min(offset+10,count)+" / "+count,0,-228,30,300);
        ActionButton(dialog,"›",225,-228,102,()=>ChooseStage(mode,title,offset+11),h:102,skin:"Round",glyph:"arrow_right",enabled:offset+10<max);
        var selected = new ChallengeRules(mode,stage);
        string tactic=ModeTactics.Enabled(mode,stage) ? mode switch
        {
            ChallengeMode.Rescue => L("Rescue before the flame goes out","Cứu ma trước khi lửa tắt"),
            ChallengeMode.Precision => L("Alternate wall banks","Dội tường luân phiên"),
            _ => L("Shatter armor and defeat the boss","Phá giáp và hạ trùm")
        } : "";
        if (tactic!="") tactic=(stage%5==0 ? L("Hard • ","Khó • ") : "")+tactic;
        Label(dialog,tactic!="" ? tactic : mode==ChallengeMode.TimeAttack ? selected.Seconds+L(" seconds • Clear the board"," giây • Dọn sạch bàn") : selected.Shots+L(" shots • 3 medals in "," lượt • 3 huy chương trong ")+selected.Par+
            L(" shots"," lượt"),0,-316,25,555,Gold);
        ActionButton(dialog,L("Back","Quay lại"),0,-410,350,Modes);
    }

    void RequestMode(ChallengeMode mode,int stage,Action back)
    {
        var saved=Progress.Current.pressureSession;
        if (!ChallengeRun.UsesPressureSlot(mode) || !Progress.ValidPressure(saved))
        {
            StartMode(mode,stage);
            return;
        }

        var names=ModeNames();
        string Name(ChallengeMode m,int id) => names[(int)m-1]+(m==ChallengeMode.Survival ? "" : " "+id);
        Modal(L("Saved game","Ván đã lưu"));
        backAction=back;
        Label(dialog,Name((ChallengeMode)saved.mode,saved.stageId),0,258,36,550,Gold);
        Label(dialog,L("Score ","Điểm ")+saved.score.ToString("N0")+"  •  "+saved.shots+L(" shots left"," lượt còn lại"),0,181,28,550);
        ActionButton(dialog,L("Resume","Tiếp tục"),0,64,490,()=>{
            ChallengeRun.Begin((ChallengeMode)saved.mode,saved.stageId,saved);
            Go("game");
        },true,glyph:"play");
        Label(dialog,L("A new run replaces this save.","Ván mới sẽ thay thế ván đã lưu."),0,-45,26,550);
        var start=ActionButton(dialog,L("New • ","Chơi mới • ")+Name(mode,stage),0,-151,540,()=>StartMode(mode,stage));
        Caption(start.transform).fontSizeMax=30;
        ActionButton(dialog,L("Back","Quay lại"),0,-300,380,back);
    }

    void StartMode(ChallengeMode mode,int stage=1)
    {
        ChallengeRun.Begin(mode,stage);
        Go("game");
    }

    void Go(string next)
    {
        if (loading) return;
        loading = true;
        Time.timeScale = 1;
        Dim(root);
        Picture(root,"character_boo_happy",0,80,240);
        Label(root,L("Loading…","Đang tải…"),0,-100,38);
        VillageArt.ReleaseSceneArt();
        SceneManager.LoadSceneAsync(next);
    }

#if UNITY_EDITOR
    public bool ValidateChapterGrid()
    {
        int savedChapter=chapter;
        try
        {
            chapter=0;
            Build();
            for(int first=1;first<=LevelData.CampaignLength;first+=15)
            {
                int count=Mathf.Min(15,LevelData.CampaignLength-first+1);
                if(tiles.Count!=count) return false;
                for(int i=0;i<count;i++)
                {
                    int id=first+i;
                    bool unlocked=id==1 || PlayerPrefsMapProgressManager.IsCompleted(id) ||
                        PlayerPrefsMapProgressManager.IsCompleted(id-1);
                    var tile=tiles[i].GetComponent<UiButton>();
                    if(!tile || tile.name!=id.ToString() || tile.interactable!=unlocked ||
                        !Resources.Load<TextAsset>("Levels/"+id)) return false;
                }
                var next=page.Find("Progress/Next chapter").GetComponent<UiButton>();
                if(next.interactable!=(first+count<=LevelData.CampaignLength)) return false;
                if(next.interactable) next.onClick.Invoke();
            }
            return true;
        }
        finally { chapter=savedChapter; Build(); }
    }
#endif

    void Map()
    {
        var profile = Progress.Current;
        int first = chapter*15+1;
        int total = Mathf.Min(15,LevelData.CampaignLength-first+1);
        var banner = Band(Node(page,"Chapter",0,0,752,176),.077f);
        Face("Capsule",banner,0,0,618,124);
        Label(banner,Chapters[chapter],0,3,47,493,Gold);
        var progress = Band(Node(page,"Progress",0,0,772,96),.157f);
        int earned = 0;
        for (int i=0;i<total;i++) earned += Stars(first+i);
        Label(progress,L("Chapter ","Chương ")+(chapter+1),-129,0,32,234);
        Picture(progress,"star_gold",14,0,50);
        Label(progress,earned+" / "+(3*total),140,0,32,195);
        ActionButton(progress,"Previous chapter",-328,0,102,()=>{chapter--; Build();},false,102,"Round","arrow_left",chapter>0);
        ActionButton(progress,"Next chapter",328,0,102,()=>{chapter++; Build();},false,102,"Round","arrow_right",first+total<=LevelData.CampaignLength);
        for (int i=0;i<total;i++)
        {
            int n = first+i;
            bool complete = PlayerPrefsMapProgressManager.IsCompleted(n);
            bool active = n==1 || complete || PlayerPrefsMapProgressManager.IsCompleted(n-1);
            var tile = ActionButton(page,n.ToString(),(i%3-1)*209,0,151,()=>Launch(n),false,151,"Tile");
            Band((RectTransform)tile.transform,.253f+i/3*.119f);
            tiles.Add((RectTransform)tile.transform);
            tile.interactable = active;
            var number = Caption(tile.transform);
            number.fontSizeMax = active ? 53 : 31;
            number.rectTransform.sizeDelta = new Vector2(106,75);
            number.rectTransform.anchoredPosition = new Vector2(0,20);
            if (!active)
            {
                number.rectTransform.anchoredPosition = new Vector2(-39,41);
                number.fontSizeMax = 27;
                tile.image.sprite = VillageArt.Load("level_tile_locked_purple");
                continue;
            }
            if (!complete) tile.image.sprite = VillageArt.Load("level_tile_available_purple");
            if ((Progress.Current.cupMask & CampaignCup.Bit(n))!=0)
                Picture(tile.transform,"score_cup_pumpkin",52,42,47);
            int stars = Stars(n);
            for (int j=0;j<3;j++)
                Picture(tile.transform,j<stars?"star_gold":"star_empty",(j-1)*36,-32,37);
        }
        ScaleArt();
        var nav = Band(Node(page,"Navigation",0,0,797,109),.839f);
        ActionButton(nav,L("Home","Trang chủ"),-253,0,235,()=>Go("menu"),glyph:"home");
        ActionButton(nav,L("Daily","Hằng ngày"),0,0,243,Daily,glyph:"calendar");
        ActionButton(nav,L("Collection","Bộ sưu tập"),253,0,247,Collection,glyph:"book");
        var counters = Band(Node(page,"Resources",0,0,787,90),.937f);
        for (int i=0;i<3;i++)
        {
            float x=(i-1)*252;
            Face("Capsule",counters,x,0,238,84);
            Picture(counters,i==0?"bubble_red_heart":i==1?"coin_gold":"gem_pink",x-66,0,57);
        }
        previousLives = InitScript.Lifes;
        lives = Label(counters,previousLives+" / "+InitScript.CapOfLife,-222,1,29,123);
        Label(counters,profile.coins.ToString("N0"),30,1,29,120);
        Label(counters,InitScript.Gems.ToString("N0"),282,1,29,120);
    }

    static int Stars(int level) => Mathf.Clamp(PlayerPrefs.GetInt($"Level.{level:000}.StarsCount"),0,3);

    void Launch(int level)
    {
        if (!InitScript.Instance.TrySpendLife())
        {
            Modal(L("Rest a little","Nghỉ một chút"));
            Label(dialog,L("Lives refill over time.","Mạng sẽ tự hồi theo thời gian."),0,10,31);
            ActionButton(dialog,L("Back","Quay lại"),0,-230,375,Build);
            return;
        }
        PlayerPrefs.SetInt("OpenLevel",level);
        InitScript.openLevel = level;
        PlayerPrefs.Save();
        Go("game");
    }

    // The nine-slice is a runtime sprite, owned by this screen. A static
    // reference would pin the panel texture even after leaving the menu.
    Sprite frame;

    partial void DisconnectServices();

    void OnDestroy()
    {
        sealAim?.Dispose();
        DisconnectServices();
        if(winterSwap) Destroy(winterSwap); if(winterChip) Destroy(winterChip); if(originalCapsule) Destroy(originalCapsule);
        if (frame) Destroy(frame);
        // Retry, checkpoint resume and direct loads can bypass Go().
        // Drop lookup references only. Other live views retain their own sprites.
        VillageArt.ReleaseSceneArt();
    }

    void Modal(string title,string skin=null)
    {
        HideBanner();
        backAction = null;
        ResetPanel(ref dialog);
        dialog = Node(root,"Dialog",0,0,720,1100);
        Dim(dialog);
        if(skin!=null && AdventureArt.Current!=SeasonWorld.Tet && SeasonSkin.Find(skin))
        {
            SkinFace(Node(dialog,"Season frame",0,0,788,1120).gameObject.AddComponent<Image>(),skin);
            Label(dialog,title,0,497,37,504,Gold);
            return;
        }
        if(AdventureArt.Available)
        {
            string slot=title==L("Settings","Cài đặt") ? "panel_settings" : title==L("Ghost album","Bộ sưu tập ma") ? "panel_collection" :
                title==L("Shop","Cửa hàng") ? "panel_shop" : "panel_large";
            var panel=Picture(dialog,slot,0,0,780);
            panel.rectTransform.sizeDelta=new Vector2(774,1100);
            Style(panel,slot);
            // A screen-owned sprite preserves the lifecycle contract on direct scene changes.
            if(frame) Destroy(frame);
            frame=Instantiate(panel.sprite);
            panel.sprite=frame;
            panel.raycastTarget=true;
            Face("Capsule",dialog,0,458,594,92);
            Label(dialog,title,0,458,40,525,Gold);
            return;
        }
        var art = VillageArt.Load("panel_purple_witch");
        if (art)
        {
            if (!frame)
                frame = Sprite.Create(art.texture,art.rect,new Vector2(.5f,.5f),100f,0,
                    SpriteMeshType.FullRect,ThemeArt.Winter?new Vector4(0,56,0,122):new Vector4(52,50,50,112));
            var body = Node(dialog,"Witch frame",0,0,788,1160).gameObject.AddComponent<Image>();
            body.sprite = frame;
            body.type = Image.Type.Sliced;
            body.pixelsPerUnitMultiplier = ThemeArt.Winter?353f/788:.52f;
            body.raycastTarget = true;
        }
        Face("Ribbon",dialog,0,423,646,280);
        Label(dialog,title,0,458,43,388,Gold);
    }

    void Daily()
    {
        Modal(L("Daily challenge","Thử thách ngày"));
        Picture(dialog,AdventureArt.Available?"icon_gift":"special_pumpkin_bomb",0,214,212);
        Label(dialog,L("Weekly wins  ","Thắng tuần  ")+Progress.WeeklyWins+" / "+Progress.WeeklyTarget,0,43,36);
        ActionButton(dialog,Progress.DailyReady ? L("Claim gift","Nhận quà") : L("Claimed","Đã nhận"),0,-88,495,()=>{if(Progress.ClaimDaily()) AdventureFx.Accent("chest_opening",Vector2.zero);Daily();}).interactable = Progress.DailyReady;
        ActionButton(dialog,L("Play level ","Chơi màn ")+Progress.DailyLevel,0,-225,515,()=>Launch(Progress.DailyLevel),true);
        ActionButton(dialog,L("Back","Quay lại"),0,-373,309,Build);
    }

    void Collection()
    {
        if(AdventureArt.Available) { AlbumCards(Progress.Current.albumMask); return; }
        var p = Progress.Current;
        Modal(L("Ghost album","Bộ sưu tập ma"));
        Label(dialog,L("Tokens  ","Thẻ  ")+p.tokens+"     "+L("Coins  ","Xu  ")+p.coins,0,285,28);
        var names = Companions;
        for (int i=0;i<6;i++)
        {
            int index=i;
            bool unlocked = (p.albumMask & (1<<i)) != 0;
            string state = i == Progress.Companion ? L("Active","Đã chọn") : unlocked ? L("Owned","Đã có") : L("Locked","Khóa");
            var entry = ActionButton(dialog,names[i]+" • "+state,i%2==0?-154:154,164-i/2*117,296,()=>Detail(index),i == Progress.Companion);
            SpellPicture(entry.transform,i==0 ? "character_boo_happy" : VillageArt.Special(Profile.Spell(i)),-101,0,54);
            var caption = Caption(entry.transform);
            caption.rectTransform.anchoredPosition = new Vector2(25,3);
            caption.rectTransform.sizeDelta = new Vector2(183,68);
            caption.textWrappingMode = TextWrappingModes.Normal;
        }
        Label(dialog,UnlockCost(),0,-139,24,604,Gold);
        ActionButton(dialog,L("Profile • ","Hồ sơ • ")+p.AchievementCount+"/36",0,-240,507,ProfilePanel,true);
        ActionButton(dialog,L("Shop","Cửa hàng"),-143,-380,268,()=>OpenShop(false));
        ActionButton(dialog,L("Back","Quay lại"),143,-380,268,Build);
    }

    // Optional implementation is compiled into the Play QA variant only.
    partial void PlayOptions(ref Action<TMP_Text> signIn, ref Func<string,string> price,ref string state);

    void ProfilePanel() => RecordsPage(false);

    void RecordsPage(bool more)
    {
        Modal(L("My profile","Hồ sơ"));
        backAction=Collection;
        var p=Progress.Current;
        Label(dialog,L("Records ","Kỷ lục ")+(more ? "2/2" : "1/2"),0,280,30,340,Gold);
        ActionButton(dialog,"‹",-225,280,84,ProfilePanel,h:84,skin:"Round",glyph:"arrow_left",enabled:more);
        ActionButton(dialog,"›",225,280,84,()=>RecordsPage(true),h:84,skin:"Round",glyph:"arrow_right",enabled:!more);
        string[] names={L("Campaign","Chiến dịch"),L("Orbit","Quỹ đạo"),L("Rescue","Giải cứu"),
            L("Boss","Đấu trùm"),L("Survival","Sinh tồn"),L("Precision","Chính xác")};
        if (more) names=new[]{L("Wave Run","Theo đợt"),L("Time Attack","Đua giờ"),L("Clear All","Dọn sạch"),
            L("Best wave • Run","Đợt cao nhất • Theo đợt"),L("Best wave • Survival","Đợt cao nhất • Sinh tồn")};
        var scores=more ? p.OtherRecords() : p.PersonalRecords();
        for (int i=0;i<scores.Length;i++)
        {
            Label(dialog,names[i],-110,204-54*i,27,298);
            Label(dialog,scores[i].ToString(),142,204-54*i,28,200,Mint);
        }
        Action<TMP_Text> login=null;
        Func<string,string> price=null;
        string state=L("Offline • Records saved locally","Ngoại tuyến • Kỷ lục lưu trên máy");
        PlayOptions(ref login,ref price,ref state);
        var status=Label(dialog,state,0,-132,23,570,Cream,76);
        status.textWrappingMode=TextWrappingModes.Normal;
        if (login!=null) ActionButton(dialog,"Google Play Games",0,-223,485,()=>login(status),h:96);
        else Label(dialog,"Ghost Bubble Halloween  •  "+Application.version,0,-207,23,558,Gold);
        ActionButton(dialog,L("Achievements","Thành tích"),0,-328,485,()=>Badges(0),true,96);
        ActionButton(dialog,L("Back","Quay lại"),0,-433,420,Collection,h:96);
#if DEVELOPMENT_BUILD
        Debug.Log("GB_PROFILE_PANEL records="+scores.Length);
#endif
    }

    void Badges(int group)
    {
        Modal(L("Achievements","Thành tích"));
        backAction=ProfilePanel;
        string[] names={L("Levels cleared","Màn đã qua"),L("Stars","Sao"),L("Best score","Kỷ lục"),
            L("Three-star levels","Màn ba sao"),L("Daily wins","Thắng ngày"),L("Companions","Bạn đồng hành")};
        Label(dialog,names[group]+"   "+(group+1)+"/6",0,267,30,550,Gold);
        var p=Progress.Current;
        for (int i=0;i<6;i++)
        {
            int index=6*group+i;
            bool done=(p.achievements & (1L<<index))!=0;
            string goal=index==35 ? L("Weekly reward","Quà tuần") : Profile.Milestone(group,i).ToString();
            Label(dialog,goal,-104,176-65*i,26,276);
            Label(dialog,done ? L("Earned","Đã đạt") : L("Locked","Chưa đạt"),136,176-65*i,25,200,done ? Mint : Cream);
        }
        ActionButton(dialog,L("Previous","Trước"),-140,-262,250,()=>Badges((group+5)%6),h:96);
        ActionButton(dialog,L("Next","Sau"),140,-262,250,()=>Badges((group+1)%6),h:96);
        ActionButton(dialog,L("Back","Quay lại"),0,-377,400,ProfilePanel);
#if DEVELOPMENT_BUILD
        Debug.Log("GB_BADGES group="+group);
#endif
    }

    // All money and ad entry points are absent from the offline player.
    partial void DemoAds(ref System.Action<TMP_Text,System.Action> video, ref System.Action banner);
    partial void HideBanner();
    partial void ResultBreak();
    partial void FetchPrices(TMP_Text status, System.Action refresh);
    bool shopFromHome;
    void OpenShop(bool home) { shopFromHome=home; Shop(); }

    void Shop()
    {
#if !GB_PRODUCTION_COMMERCE && !GB_PLAYER_PREVIEW && !GB_PRODUCTION_FREE
        if(AdventureArt.Available) { ShopCards(); return; }
#endif
        Modal(L("Shop","Cửa hàng"));
        backAction=shopFromHome ? Build : Collection;
        var p=Progress.Current;
        Picture(dialog,"coin_gold",-220,285,64);
        Label(dialog,p.coins+L(p.coins==1 ? " coin" : " coins"," xu"),-105,285,30,181,Gold);
        Picture(dialog,AdventureArt.Available?"icon_ticket":"score_cup_pumpkin",58,285,66);
        Label(dialog,p.tickets+L(p.tickets==1 ? " ticket" : " tickets"," vé"),168,285,29,155,Mint);
        Label(dialog,L("1 ticket • Effect by mode","1 vé • Tác dụng tùy chế độ"),0,203,30,553);
        string[] names={L("+3 shots","+3 lượt"),L("+10 sec","+10 giây"),L("Refill flame","Hồi lửa")};
        string[] art={"bubble_blue_moon","special_thunder_spell","special_inferno_ball"};
        for (int i=0;i<3;i++)
        {
            Picture(dialog,art[i],(i-1)*166,114,90);
            Label(dialog,names[i],(i-1)*166,42,24,158,Gold);
        }
        Label(dialog,L("Continue or equip a spell. Retry is free.","Tiếp tục hoặc chọn phép. Chơi lại miễn phí."),0,-11,23,548);
        bool enough=p.coins>=Progress.ContinueCost;
        var message=Label(dialog,enough ? L("Assisted runs stay off the rankings.","Ván dùng trợ giúp không xếp hạng.") :
            L("Earn coins from clears and daily gifts.","Kiếm xu khi qua màn và nhận quà ngày."),0,-169,23,552);
        ActionButton(dialog,L("1 ticket • ","1 vé • ")+Progress.ContinueCost+L(" coins"," xu"),0,-92,494,()=>{
            if (Progress.BuyTicket()) Shop(); else message.text=L("Not saved","Chưa lưu được");
        },true,99,enabled:enough);
#if GB_PRODUCTION_COMMERCE
        ProductionShop(message);
#elif GB_PLAYER_PREVIEW || GB_PRODUCTION_FREE
        ActionButton(dialog,L("Ticket guide","Cách dùng vé"),0,-249,459,TicketGuide,h:88);
        ActionButton(dialog,L("Back","Quay lại"),0,-369,410,backAction);
#else
        System.Action<TMP_Text> login=null;
        System.Func<string,string> price=null;
        string state="";
        PlayOptions(ref login,ref price,ref state);
        System.Action<TMP_Text,System.Action> video=null;
        System.Action banner=null;
        DemoAds(ref video,ref banner);
        if (video!=null)
        {
            ActionButton(dialog,L("Video rewards","Quà video"),-138,-250,270,()=>video(message,Shop),h:87);
            ActionButton(dialog,L("Test ads","QC thử"),138,-250,238,banner,h:87);
        }
        else ActionButton(dialog,L("Ticket guide","Cách dùng vé"),0,-249,459,TicketGuide,h:88);
        if (price!=null) ActionButton(dialog,L("Play prices","Giá Play"),-137,-369,254,()=>Prices(price));
        ActionButton(dialog,L("Back","Quay lại"),price==null ? 0 : 137,-369,price==null ? 410 : 254,backAction);
#endif
    }

    void TicketGuide()
    {
        Modal(L("Tickets","Vé trợ giúp"));
        backAction=Shop;
        for(int i=0;i<6;i++) SpellPicture(dialog,VillageArt.Special((SpecialKind)(i+1)),(i-2.5f)*87,204,80);
        Label(dialog,L("Pause in Rescue, Precision, Boss or Wave Run. Pick a spell with an empty slot.","Tạm dừng khi giải cứu, bắn chính xác, đấu trùm hoặc chơi theo đợt. Chọn phép khi có ô trống."),0,48,27,525,Cream,166).textWrappingMode=TextWrappingModes.Normal;
        Label(dialog,L("Or choose Continue after a loss when offered. One aid per run. No ranking.","Hoặc chọn Tiếp tục sau khi thua nếu có. Mỗi ván một trợ giúp. Không xếp hạng."),0,-150,27,520,Gold,166).textWrappingMode=TextWrappingModes.Normal;
        ActionButton(dialog,L("Back","Quay lại"),0,-362,407,Shop);
    }

#if !GB_PLAYER_PREVIEW && !GB_PRODUCTION_FREE && !GB_PRODUCTION_COMMERCE
    void Prices(System.Func<string,string> lookup)
    {
#if UNITY_ANDROID && GB_INTERNAL_PLAY && GB_TEST_CHECKOUT
        TestStore();
#else
        Modal("Google Play");
        backAction=Shop;
        string[] skus={StoreLedger.Coins,StoreLedger.CoinsLarge,StoreLedger.Ticket,StoreLedger.Tickets};
        string[] names={L("100 coins","100 xu"),L("500 coins","500 xu"),L("1 ticket","1 vé"),L("5 tickets","5 vé")};
        for (int i=0;i<4;i++)
        {
            int y=255-i*102;
            Picture(dialog,i<2 ? "coin_gold" : "score_cup_pumpkin",-216,y,72);
            Label(dialog,names[i],-96,y,27,166);
            Label(dialog,lookup(skus[i]) ?? L("Unavailable","Chưa có giá"),133,y,25,248,Mint);
        }
        var status=Label(dialog,L("QA only • Purchases disabled","Bản thử • Tắt thanh toán"),0,-153,25,552,Gold);
        ActionButton(dialog,L("Check Play prices","Tra giá Google Play"),0,-250,506,()=>FetchPrices(status,()=>Prices(lookup)),h:93);
        ActionButton(dialog,L("Back","Quay lại"),0,-369,410,Shop);
#endif
    }


#endif
    void Settings()
    {
        Modal(L("Settings","Cài đặt"));
        backAction = game ? PauseMenu : Build;
        string[] keys = {"Music","Sound","Haptic","ReducedMotion","Language"};
        string[] names = {L("Music","Nhạc"),L("Sound","Âm thanh"),L("Haptic","Rung"),L("Reduced motion","Giảm chuyển động"),"English / Tiếng Việt"};
        for (int i=0;i<keys.Length;i++)
        {
            string key = keys[i];
            bool on = key == "Sound" ? InitScript.sound : PlayerPrefs.GetInt(key,i<3 ? 1:0)==1;
            string suffix = i==4 ? (Vietnamese ? "VI" : "EN") : on ? L("   On","   Bật") : L("   Off","   Tắt");
            var row = ActionButton(dialog,names[i],0,279-112*i-(i==4?43:0),572,()=>{
                PlayerPrefs.SetInt(key,on ? 0 : 1);
                PlayerPrefs.Save();
                ApplyAudio();
                Progress.SaveSettings();
                Settings();
            });
            {
                if(AdventureArt.Available)
                {
                    row.transition=Selectable.Transition.ColorTint;
                    Style(row.image,"ui_card_normal");
                    var suffixId=on?"_on":"_off";
                    string kind=i switch {0=>"music"+suffixId,1=>"sound"+suffixId,2=>"vibration"+suffixId,
                        3=>"reduced_motion",_=>"language"};
                    Picture(row.transform,"icon_"+kind,-212,0,55);
                }
                var title = Caption(row.transform);
                title.alignment = TextAlignmentOptions.MidlineLeft;
                title.rectTransform.sizeDelta = new Vector2(AdventureArt.Available ? 252 : 295,65);
                title.rectTransform.anchoredPosition = new Vector2(AdventureArt.Available?-42:-57,3);
                Label(row.transform,suffix.Trim(),153,3,34,105,on ? Mint : Cream);
            }
        }
        Label(dialog,L("Less motion reduces trails and animations","Giảm chuyển động giúp bớt vệt bóng và hoạt ảnh"),0,-135,25,574);
        ActionButton(dialog,L("Done","Xong"),0,-327,530,backAction,true);
#if UNITY_ANDROID
        ActionButton(dialog,L("Graphics","Đồ họa"),-146,-440,276,GraphicsOptions,false,96);
        ActionButton(dialog,L("Privacy","Riêng tư"),146,-440,276,()=>PrivacyCenter(0),false,96);
#endif
    }

    partial void PrivacyChoices(ref Action<TMP_Text> open);

    // Offline pages remain readable even when the ad or payment provider is unavailable.
    void PrivacyCenter(int page)
    {
        Modal(L("Privacy","Quyền riêng tư"));
        backAction=Settings;
        Action<TMP_Text> options=null;
        PrivacyChoices(ref options);
        bool ads=options!=null;
        int pages=ads ? 4 : 3;
        string title,body;
        switch (page)
        {
            case 0:
                title=L("On this device","Trên thiết bị");
                body=L("Ghost Bubble Adventure saves progress, rewards, settings and unfinished games on this device. You can play offline. Clearing app storage can permanently erase progress. There is no cloud save in this build.",
                       "Ghost Bubble Adventure lưu tiến trình, phần thưởng, cài đặt và ván dở trên máy. Bạn có thể chơi ngoại tuyến. Xóa dữ liệu ứng dụng có thể làm mất tiến trình vĩnh viễn. Bản này chưa lưu trên đám mây.");
                break;
            case 1:
                title=L("Google Play","Google Play");
#if GB_PRODUCTION_COMMERCE
                body=L("Google Play handles purchases. A code derived from your Play Games ID links purchases to a separate balance on this device. We save product and order records to prevent duplicate rewards. Used items cannot be restored.",
                       "Google Play xử lý thanh toán. Mã tạo từ ID Play Games liên kết đơn với ví riêng trên máy. Game lưu thông tin sản phẩm và đơn để tránh cấp trùng. Không thể khôi phục vật phẩm đã dùng.");
            break;
            case 2 when ads:
                title=L("Advertising","Quảng cáo");
                body=L("Google may process IP address, approximate location, device IDs, interactions and diagnostics for ads, analytics and fraud prevention. Review choices below where available. Reward videos are optional.",
                       "Google có thể xử lý IP, vị trí gần đúng, mã thiết bị, tương tác và chẩn đoán để quảng cáo, phân tích và chống gian lận. Xem tùy chọn bên dưới nếu có. Xem video nhận quà là tự nguyện.");
#elif GB_PRODUCTION_FREE
                body=L("Play Games may sign you in and process your player ID. Progress stays on this device. The shop uses coins earned in the game. No ads or real-money purchases.",
                       "Play Games có thể đăng nhập và xử lý mã người chơi. Tiến trình lưu trên máy. Cửa hàng dùng xu kiếm trong game. Không quảng cáo, không mua bằng tiền thật.");
#else
                body=ads ? L("Play Games can sign you in. Play handles payments. The test wallet uses a derived player ID, product IDs and transaction records to prevent duplicate grants. It stays separate from your game. Only use test cards.",
                             "Play Games có thể tự đăng nhập. Play xử lý thanh toán. Ví thử dùng mã tạo từ ID người chơi, mã sản phẩm và lịch sử đơn để tránh cấp trùng. Ví thử tách khỏi trò chơi. Chỉ dùng thẻ thử.")
                         : L("Play Games may sign you in and process your player ID. Signing in does not move your local progress between devices.",
                             "Play Games có thể đăng nhập và xử lý mã người chơi. Đăng nhập không chuyển tiến trình cục bộ giữa các thiết bị.");
                break;
            case 2 when ads:
                title=L("Advertising","Quảng cáo");
                body=L("Google may process IP address, approximate location, device IDs, interactions and diagnostics for ads, analytics and fraud prevention, even for tests. Review your choices below where available. Videos are optional.",
                       "Google có thể xử lý IP, vị trí gần đúng, mã thiết bị, tương tác và chẩn đoán để quảng cáo, phân tích và chống gian lận, kể cả khi thử. Xem lựa chọn bên dưới nếu có. Xem video là tự nguyện.");
#endif
                break;
            default:
                title=L("Contact and deletion","Liên hệ và xóa dữ liệu");
                body=L("Local records remain until replaced or deleted. Clearing storage does not delete Google's records. Manage those in your Google Account. Contact Midflow via App support on Google Play for privacy requests. Never send payment tokens.",
                       "Dữ liệu trên máy được giữ tới khi bị thay thế hoặc xóa. Xóa trên máy không xóa hồ sơ của Google. Quản lý hồ sơ trong Tài khoản Google. Liên hệ Midflow qua Hỗ trợ ứng dụng trên Play. Không gửi mã giao dịch.");
                break;
        }
        Label(dialog,title,0,297,32,530,Gold);
        Label(dialog,body,0,111,27,532,Cream,291).textWrappingMode=TextWrappingModes.Normal;
        ActionButton(dialog,L("Previous","Trước"),-190,-115,206,()=>PrivacyCenter(page-1),h:96,enabled:page>0);
        Label(dialog,(page+1)+" / "+pages,0,-115,25,155);
        ActionButton(dialog,L("Next","Sau"),190,-115,206,()=>PrivacyCenter(page+1),h:96,enabled:page+1<pages);
        var note=Label(dialog,"",0,-302,22,544,Gold,62);
        note.textWrappingMode=TextWrappingModes.Normal;
        if (ads) ActionButton(dialog,L("Ad privacy choices","Tùy chọn quảng cáo"),0,-218,530,()=>options(note),h:96);
        ActionButton(dialog,L("Back","Quay lại"),0,-393,420,Settings,h:96);
    }

    void GraphicsOptions()
    {
        Modal(L("Graphics","Đồ họa"));
        backAction=Settings;
        Label(dialog,L("Choose a maximum render width. Lower values use less graphics memory. Applies next launch.",
            "Chọn chiều rộng tối đa. Mức thấp tiết kiệm bộ nhớ đồ họa. Áp dụng khi mở lại game."),
            0,252,28,522,Cream,142).textWrappingMode=TextWrappingModes.Normal;
        int selected=PlayerPrefs.GetInt("RenderWidth",0);
        int y=103;
        foreach (int width in new[]{0,900,720})
        {
            string option=width==0 ? L("Native","Gốc") : width+" px";
            bool active=selected==width;
            ActionButton(dialog,option+(active ? L(" • Selected"," • Đã chọn") : ""),0,y,518,()=>{
                PlayerPrefs.SetInt("RenderWidth",width);
                PlayerPrefs.Save();
                GraphicsOptions();
            },active,96);
            y-=114;
        }
        ActionButton(dialog,L("Back","Quay lại"),0,-322,402,Settings);
    }

    void SurvivalAid()
    {
        Modal(L("Survival tools","Dụng cụ sinh tồn"));
        backAction=PauseMenu;
        Label(dialog,L("Choose once • Free • No ranking","Chọn một lần • Miễn phí • Không xếp hạng"),0,290,26,570,Gold);
        var p=ChallengeRun.Pressure;
        string[] actions={L("Freeze • Delay drop 5s","Đóng băng • Hoãn hạ 5 giây"),
            L("Push back • Undo 1 drop","Đẩy lên • Lùi 1 hàng"),
            L("Hammer • Break lowest 3 next shot","Búa • Phá 3 bóng thấp nhất sau cú tới")};
        for (int n=0;n<actions.Length;n++)
        {
            int choice=n;
            ActionButton(dialog,actions[n],0,151-n*124,539,()=>{
                if (!p.UseSurvivalAid(choice,game.Session.Sequence)) return;
                if (choice==1)
                {
                    game.Balls.parent.position+=Vector3.up*.58f;
                    Physics2D.SyncTransforms();
                }
                Progress.Capture(true);
                PauseMenu();
            },enabled:n!=1 || p.drops==1);
        }
        Label(dialog,L("Push back only between the two row drops.","Chỉ đẩy lên giữa hai lần hạ hàng."),0,-213,24,540);
        ActionButton(dialog,L("Back","Quay lại"),0,-345,390,PauseMenu);
    }

    void SpellOffer()
    {
        Modal(L("Special bubble","Bóng đặc biệt"));
        backAction=PauseMenu;
        var wallet=Progress.AidWallet;
        bool ticket=wallet.tickets>0;
        var quote=new AidQuote(wallet,Progress.ContinueCost);
        string cost=ticket ? L("1 ticket","1 vé") : Progress.ContinueCost+L(" coins"," xu");
        if (wallet!=Progress.Current) cost+=" • Google Play";
        Label(dialog,L("Choose one • ","Chọn một • ")+cost,0,295,32,550,Gold);
        Label(dialog,L("Replaces Continue • Unranked • At most 1 medal","Thay quyền tiếp tục • Không xếp hạng • Tối đa 1 huy chương"),
            0,222,24,532,Cream,74).textWrappingMode=TextWrappingModes.Normal;
        string[] names={L("Bomb","Bom"),L("Rocket","Tên lửa"),L("Thunder","Sét"),L("Rainbow","Cầu vồng"),L("Ghost","Ma"),L("Inferno","Lửa")};
        Label(dialog,L("Tickets ","Vé ")+wallet.tickets+L("   Coins ","   Xu ")+wallet.coins,0,-245,26,560,Gold);
        for (int i=0;i<names.Length;i++)
        {
            var spell=(SpecialKind)(i+1);
            string name=names[i];
            var button=ActionButton(dialog,name,i%2==0?-151:151,112-126*(i/2),294,()=>{
                Modal(name);
                backAction=SpellOffer;
                SpellPicture(dialog,VillageArt.Special(spell),0,178,178);
                Label(dialog,L("Equip for ","Trang bị với ")+cost+"?",0,27,31,500);
                var result=Label(dialog,"",0,-40,24,500,Gold);
                ActionButton(dialog,L("Equip","Trang bị"),0,-139,431,()=>{
                    if (ChallengeRun.Equip(spell,quote)) ResumeGame();
                    else result.text=L("Unavailable • No charge","Không khả dụng • Chưa trừ");
                },true);
                ActionButton(dialog,L("Cancel","Hủy"),0,-300,360,SpellOffer);
            },h:113,enabled:ticket || wallet.coins>=Progress.ContinueCost);
            SpellPicture(button.transform,VillageArt.Special(spell),-88,0,65);
            var caption=Caption(button.transform);
            caption.rectTransform.anchoredPosition=new Vector2(31,0);
            caption.rectTransform.sizeDelta=new Vector2(165,50);
            caption.fontSizeMax=29;
        }
        ActionButton(dialog,L("Back","Quay lại"),0,-371,338,PauseMenu);
    }

    void PauseMenu()
    {
        Modal(L("Paused","Tạm dừng"),"popup_pause");
        backAction = ResumeGame;
        if (ChallengeRun.Survival)
        {
            bool ready=game.Session.Sequence>=3 && game.Session.Phase==ShotPhase.Ready && !Grid.waitForAnim;
            ActionButton(dialog,ChallengeRun.Assisted ? L("Tool used","Đã dùng dụng cụ") :
                ready ? L("Free survival tools","Dụng cụ miễn phí") : L("Tools after 3 shots","Dụng cụ sau 3 lượt"),
                0,304,485,SurvivalAid,false,88,enabled:ready && !ChallengeRun.Assisted);
        }
        if (ChallengeRun.Mode is ChallengeMode.Rescue or ChallengeMode.Boss or ChallengeMode.Endless or ChallengeMode.Precision)
            ActionButton(dialog,ChallengeRun.Assisted ? L("Aid used","Đã dùng hỗ trợ") :
                ChallengeRun.CanEquip ? L("Special bubble","Bóng đặc biệt") : L("Need a free slot and ready shot","Cần ô trống và sẵn sàng bắn"),
                0,303,502,SpellOffer,false,88,enabled:ChallengeRun.CanEquip);
        ActionButton(dialog,L("Settings","Cài đặt"),0,188,509,Settings,glyph:"settings");
        ActionButton(dialog,ChallengeRun.Active && !ChallengeRun.SavesRun ? L("Home","Trang chủ") : L("Save & Home","Lưu về trang chủ"),0,45,509,()=>{
            if (ChallengeRun.SavesRun)
            {
                var previous = Progress.RunSave;
                Progress.Capture(true);
                if (!Progress.SaveOk || previous==Progress.RunSave)
                {
                    Modal(L("Save unavailable","Chưa thể lưu"));
                    backAction=PauseMenu;
                    Label(dialog,Progress.SaveOk ? L("Resume, then save between shots.","Tiếp tục và lưu giữa hai lượt.") :
                        L("Check storage and retry.","Kiểm tra bộ nhớ rồi thử lại."),0,82,28,560);
                    ActionButton(dialog,L("Back","Quay lại"),0,-108,365,PauseMenu);
                }
                else Go("menu");
                return;
            }
            if (ChallengeRun.Active)
            {
                Modal(L("Leave run?","Bỏ lượt chơi?"));
                backAction = PauseMenu;
                Label(dialog,L("Run progress will be lost.","Tiến trình lượt này sẽ mất."),0,120,30);
                ActionButton(dialog,L("Home","Trang chủ"),0,-50,450,()=>Go("menu"));
                ActionButton(dialog,L("Cancel","Hủy"),0,-225,450,PauseMenu,true);
                return;
            }
            {
                var old = Progress.Current.session;
                Progress.Capture(true);
                if (!Progress.SaveOk || old == Progress.Current.session)
                {
                    Label(dialog,L("Cannot save yet. Resume and retry.","Chưa thể lưu. Chơi tiếp rồi thử lại."),0,337,23,660,Gold);
                    return;
                }
            }
#if DEVELOPMENT_BUILD
            Debug.Log($"GB_HOME level={game.currentLevel} sequence={game.Session.Sequence} left={LevelData.LimitAmount}");
#endif
            settings.gameObject.SetActive(false);
            Go("menu");
        });
        if (ChallengeRun.Active)
            ActionButton(dialog,L("Restart","Chơi lại"),0,-100,509,()=>{
                Modal(L("Restart?","Chơi lại?"));
                backAction = PauseMenu;
                Label(dialog,L("Discard this run?","Bỏ tiến trình lượt này?"),0,124,29);
                ActionButton(dialog,L("Restart","Chơi lại"),0,-48,446,()=>{
                    settings.gameObject.SetActive(false);
                    if (ChallengeRun.SeasonStage>0) { PlayTet(ChallengeRun.SeasonStage); return; }
                    if (ChallengeRun.Mode==ChallengeMode.Endless) { StartMode(ChallengeMode.Endless); return; }
                    if (game.Session.Phase==ShotPhase.Ready && !ChallengeRun.Finished && CanReuseGrid())
                        StartCoroutine(RestartBoard());
                    else StartMode(ChallengeRun.Mode,ChallengeRun.StageId);
                });
                ActionButton(dialog,L("Cancel","Hủy"),0,-217,410,PauseMenu,true);
            },glyph:"retry");
        ActionButton(dialog,L("Resume","Tiếp tục"),0,-307,509,ResumeGame,true);
    }

    System.Action backAction;
    bool CanReuseGrid() => LevelData.mode==ModeGame.Vertical && !game.BoardBusy &&
        !Grid.waitForAnim && !mainscript.StopControl && !InitScript.Instance.BoostActivated;

    System.Collections.IEnumerator RestartBoard()
    {
        loading=true;
        backAction=null;
        Time.timeScale=1;
        GamePlay.Instance.GameStatus=GameState.BlockedGame;
        ChallengeRun.Begin(ChallengeRun.Mode,ChallengeRun.StageId);
        AdventureFx.ResetPool();
        foreach(var pot in game.scorePots) pot.CancelFeedback();
        game.ResetAttempt();
        ResetPanel(ref page);
        // Finish delayed Destroy calls before spawning the next board.
        yield return null;
        game.creatorBall.Initialize(true);
        yield return null;
        introduced=false;
        previousProgress=shownTurn=tacticalTurn=lastTurn=lastTier=lastFlame=shownSeconds=-1;
        celebrateAfter=0;
        peakArmor=1;
        initialCoins=Progress.Current.coins;
        initialGems=InitScript.Gems;
        Build();
        loading=false;
#if GB_QA05
        Debug.Log($"GB_QA_RETRY grid={game.creatorBall.GetInstanceID()} mode={ChallengeRun.Mode} stage={ChallengeRun.StageId} sequence={game.Session.Sequence} score={mainscript.Score} shots={LevelData.LimitAmount} flame={ChallengeRun.Tactics?.Fuse} assisted={ChallengeRun.Assisted}");
#endif
#if (DEVELOPMENT_BUILD || GB_RELEASE_PROBE)
        Debug.Log("GB_RESTART reused grid");
#if UNITY_ANDROID && !UNITY_EDITOR
        memoryRestart++;
        nextSample=Time.timeSinceLevelLoad+5f;
#endif
#endif
    }

    void ResumeGame()
    {
        settings.gameObject.SetActive(false);
        Build();
    }

    public static void ApplyAudio()
    {
        InitScript.music = PlayerPrefs.GetInt("Music",1)!=0;
        InitScript.sound = PlayerPrefs.GetInt("Sound",PlayerPrefs.GetInt("noSound")==1 ? 0 : 1)!=0;
        if (mainscript.Instance) mainscript.Instance.noSound = !InitScript.sound;
        foreach (var src in FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            bool music = src.name == "Music";
            src.mute = !(music ? InitScript.music : InitScript.sound);
            if (music || (SoundBase.Instance && src.gameObject == SoundBase.Instance.gameObject))
                src.volume = src.mute ? 0 : 1;
#if DEVELOPMENT_BUILD
            if (music || (SoundBase.Instance && src.gameObject == SoundBase.Instance.gameObject))
                Debug.Log($"GB_OUTPUT music={music} muted={src.mute} volume={src.volume} playing={src.isPlaying}");
#endif
        }
#if DEVELOPMENT_BUILD
        Debug.Log($"GB_OPTIONS music={InitScript.music} sound={InitScript.sound} haptic={PlayerPrefs.GetInt("Haptic",1)} reduced={Reduced} vi={Vietnamese}");
#endif
    }

    void OnApplicationPause(bool paused)
    {
        if(paused) switching=false;
        if (!paused && canvas) ApplyAudio();
        if (paused && game && ChallengeRun.Active && !dialog && GamePlay.Instance && GamePlay.Instance.GameStatus==GameState.Playing)
            PauseGame();
    }

    string UnlockCost() => L("Unlock • ","Mở khóa • ")+Progress.UnlockTokens+L(" tokens + "," thẻ + ")+Progress.UnlockCoins+L(" coins"," xu");

    void Detail(int id)
    {
        if(AdventureArt.Available) { AlbumDetail(id); return; }
        Modal(Companions[id]);
        backAction = Collection;
        SpellPicture(dialog,id==0 && AdventureArt.Available ? "boo_happy" : VillageArt.Special(Profile.Spell(id)),0,205,176);
        Label(dialog,Ability(id),0,48,30,610);
        bool owned = Progress.Owns(id);
        bool enough = Progress.Current.tokens >= Progress.UnlockTokens && Progress.Current.coins >= Progress.UnlockCoins;
        Label(dialog,owned ? L("Magic energy • ","Năng lượng • ")+Progress.MagicCost : UnlockCost(),0,-40,27,620,Gold);
        var status = Label(dialog,owned || enough ? "" : L("Earn more tokens and coins","Cần thêm thẻ hoặc xu"),0,-117,24);
        ActionButton(dialog,owned ? L("Select","Chọn") : L("Confirm unlock","Xác nhận mở khóa"),0,-221,506,()=>{
            if (!Progress.Owns(id) && !Progress.Unlock(id)) { status.text = L("Unlock failed","Mở khóa thất bại"); return; }
            if (Progress.Select(id)) Collection();
        },true).interactable = owned || enough;
        ActionButton(dialog,L("Back","Quay lại"),0,-370,350,Collection);
    }

    string Ability(int id) => id switch
    {
        0 => L("Ghost • phase through bubbles","Ma • xuyên bóng"),
        1 => L("Rainbow • clear one color","Cầu vồng • xóa một màu"),
        2 => L("Pumpkin • blast nearby bubbles","Bí ngô • nổ vùng lân cận"),
        3 => L("Inferno • burn a path","Lửa • đốt xuyên đường bắn"),
        4 => L("Rocket • clear a line","Tên lửa • quét một hàng"),
        _ => L("Thunder • chain lightning","Sấm • sét liên hoàn")
    };

    void HandleBack()
    {
        if (dialog)
        {
            if (backAction != null) backAction();
            else if (!game) Build();
        }
        else if (game) PauseGame();
        else if (scene == "map") Go("menu");
    }

    public static Vector2Int ProbeSize(int width, int height, int cap)
    {
        if (width <= cap || height <= width || (cap != 720 && cap != 900))
            return new Vector2Int(width, height);
        return new Vector2Int(cap, Mathf.RoundToInt((float)height * cap / width));
    }

#if UNITY_ANDROID && (DEVELOPMENT_BUILD || GB_RELEASE_PROBE) && !UNITY_EDITOR
    static bool traceMemory;
    int memoryRestart, lastTrace=-1;
    float nextSample = 5f;

    // Opt-in development census. No object references survive the sample.
    void Census()
    {
        if (!traceMemory || !game) return;
        int edges=0;
        foreach (Transform child in game.transform)
            if (child.name is "LeftBorder amber edge" or "RightBorder amber edge") edges++;
        int Count<T>() where T : UnityEngine.Object => Resources.FindObjectsOfTypeAll<T>().Length;
        string report=$"GB_CENSUS restart={memoryRestart} edges={edges} walls={(leftWall && rightWall && leftWall!=rightWall ? 2 : 0)}";
        if (memoryRestart%10==0)
        {
            long rtBytes=0;
            foreach (var texture in Resources.FindObjectsOfTypeAll<RenderTexture>())
                rtBytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture);
            report+=$" objects={Count<GameObject>()} balls={Count<ball>()} particles={Count<ParticleSystem>()} audio={Count<AudioSource>()} canvases={Count<Canvas>()} materials={Count<Material>()} meshes={Count<Mesh>()} sprites={Count<Sprite>()} textures={Count<Texture2D>()} bodies={Count<Rigidbody2D>()} colliders={Count<Collider2D>()} rtBytes={rtBytes}";
        }
        Debug.Log(report);
        // This bounded QA-only trace survives USB loss. No device or account identifiers.
        if (memoryRestart <= 100 && memoryRestart != lastTrace)
        {
            lastTrace=memoryRestart;
            try
            {
                var path=System.IO.Path.Combine(Application.persistentDataPath,"qa-census.txt");
                using var file=new System.IO.StreamWriter(path,memoryRestart!=0);
                file.WriteLine(report);
            }
            catch (System.IO.IOException) { Debug.LogWarning("QA census storage unavailable"); }
            catch (UnauthorizedAccessException) { Debug.LogWarning("QA census storage denied"); }
        }
    }
    void SampleMemory()
    {
        if (Time.timeSinceLevelLoad < nextSample) return;
        nextSample = Time.timeSinceLevelLoad + 30f;
        long allocated = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
        long reserved = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
        long managed = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
        Debug.Log($"GB_PERF scene={scene} render={Screen.width}x{Screen.height} allocated={allocated} reserved={reserved} managed={managed} texture={Texture.currentTextureMemory}");
        Census();
    }
#endif

    void LateUpdate()
    {
        if (loading) return;
#if UNITY_ANDROID && (DEVELOPMENT_BUILD || GB_RELEASE_PROBE) && !UNITY_EDITOR
        SampleMemory();
#endif
        if (Input.GetKeyDown(KeyCode.Escape)) { HandleBack(); return; }
        if(seal!=null) { SealTick(); return; }
        if (hero) hero.anchoredPosition = Vector2.up * (Reduced ? 0 : 7*Mathf.Sin(Time.unscaledTime*2f));
        if (lives && previousLives != InitScript.Lifes)
            lives.text = (previousLives = InitScript.Lifes)+" / "+InitScript.CapOfLife;
        if (game) RefreshGame();
    }
}

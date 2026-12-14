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
    static readonly string[] Chapters = {"Pumpkin Village","Moonlight Forest","Ghost Mansion","Witch's Candleworks","Stone Graveyard","Haunted Clocktower","Forbidden Library"};
    static bool Vietnamese => PlayerPrefs.GetInt("Language") == 1;
    static string L(string en, string vi) => Vietnamese ? vi : en;
    static bool Reduced => PlayerPrefs.GetInt("ReducedMotion") == 1;
    RectTransform root, page, dialog, mascot;
    static TMP_FontAsset font;
    static Material shadow;
    readonly System.Collections.Generic.List<RectTransform> tiles = new();
    RectTransform hero;
    readonly RectTransform[] orbit = new RectTransform[4];
    readonly Vector2[] home = new Vector2[4];
    readonly string[] colors = {"bubble_green_leaf","bubble_purple_star","bubble_blue_moon","bubble_red_heart"};
    int initialCoins, initialGems;
    TextMeshProUGUI lives;
    int previousLives;
    SpriteRenderer night;
    Canvas canvas;
    Camera cam;
    mainscript game;
    AnimationManager settings;
    int chapter;
    float mascotY;
    bool loading;
    string scene;
    Image background;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    static void Install(Scene scene, LoadSceneMode mode)
    {
        if ((scene.name is "menu" or "map" or "game") && VillageArt.Load("shooter_pumpkin") &&
            VillageArt.Load("Night") && VillageArt.Load("button_primary_orange"))
            GameObject.Find("Canvas").AddComponent<VillageScreen>();
    }

    void Start()
    {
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
        if (scene == "game")
        {
            game = mainscript.Instance;
            initialCoins = Progress.Current.coins;
            initialGems = InitScript.Gems;
            InstallStage();
        }
        else
        {
            background = Picture(root, "Night",0,0,900);
            background.raycastTarget = true;
        }
        Layout(Screen.safeArea, new Vector2(Screen.width,Screen.height));
        chapter = Mathf.Clamp((PlayerPrefs.GetInt("OpenLevel",1)-1)/15,0,6);
        Build();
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
        }
    }

    void ScaleArt()
    {
        float factor = root.rect.height / 1400f;
        if (hero) hero.localScale = Vector3.one * Mathf.Clamp(factor,.96f,1.10f);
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
    static Image Face(string type,Transform parent,float x,float y,float w,float h)
    {
        var image = Control(type,parent,x,y,w,h).GetComponent<Image>();
        var sprite = image.sprite;
        if (sprite.border.x > 0 && w / h > sprite.rect.width / sprite.rect.height)
        {
            image.preserveAspect = false;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = sprite.rect.height/h;
        }
        return image;
    }

    static void Dim(Transform parent)
    {
        var shade = Node(parent,"Dim gameplay",0,0,4096,4096).gameObject.AddComponent<Image>();
        shade.color = new Color(.025f,.009f,.082f,.75f);
        shade.raycastTarget = true;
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
        var b = face.GetComponent<UiButton>();
        face.name = caption;
        b.onClick.AddListener(() => {
            if (loading) return;
            DrawLine.CancelAim();
            if (SoundBase.Instance) SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot(SoundBase.Instance.click,.5f);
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
        var sprite = Resources.Load<Sprite>("GlossyV03/glyph_"+id+(enabled ? "_normal" : "_disabled"));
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
        tiles.Clear();
        ResetPanel(ref page);
        ResetPanel(ref dialog);
        page = Node(root,"Page",0,0,0,0);
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        if (game) { Hud(); return; }
        if (scene == "map") { Map(); return; }

        var lockup = Band(Node(page,"Title",0,0,740,310),.152f);
        Label(lockup,"GHOST",0,99,88);
        var title = Label(lockup,"BUBBLE",0,2,124,730,Gold);
        title.enableVertexGradient = true;
        title.color = Color.white;
        title.colorGradient = new VertexGradient(Cream,Cream,new Color(1,.48f,.035f),new Color(1,.48f,.035f));
        Label(lockup,"—  H A L L O W E E N  —",0,-93,31,665);
        hero = Band(Node(page,"Boo and bubbles",0,0,780,420),.411f);
        ScaleArt();
        mascotY = 0;
        mascot = Picture(hero,"character_boo_happy",0,0,415).rectTransform;
        for (int i=0;i<4;i++)
        {
            home[i] = new Vector2(i%2==0 ? -267 : 267,i<2 ? 109 : -102);
            orbit[i] = Picture(hero,colors[i],home[i].x,home[i].y,i<2 ? 153 : 173).rectTransform;
        }
        var play = ActionButton(page,L("Play","Chơi"),0,0,520,()=>Go("map"),true,170,glyph:"play");
        Band((RectTransform)play.transform,.648f);
        bool resume = Progress.CanResume;
        if (resume)
            Band((RectTransform)ActionButton(page,L("Resume","Chơi tiếp"),-175,0,333,()=>Progress.Resume(),false,124).transform,.773f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Band((RectTransform)ActionButton(page,L("Modes","Chế độ"),resume ? 175 : 0,0,resume ? 333 : 412,Modes,false,124,glyph:"gamepad").transform,.773f);
#endif
        Band((RectTransform)ActionButton(page,L("Settings","Cài đặt"),-174,0,336,Settings,false,116,glyph:"settings").transform,.893f);
        Band((RectTransform)ActionButton(page,L("Collection","Bộ sưu tập"),174,0,336,Collection,false,116,glyph:"book").transform,.893f);
    }

    void Modes()
    {
        Modal(L("Practice","Luyện tập"));
        string[] names = { "Ghost Rescue", "Precision Puzzle", "Boss Battle", "Endless Survival" };
        for (int i=0;i<names.Length;i++)
        {
            var mode = (ChallengeMode)(i+1);
            ActionButton(dialog,names[i],0,244-139*i,540,()=>StartMode(mode));
        }
        ActionButton(dialog,L("Back","Quay lại"),0,-375,316,Build);
    }

    void StartMode(ChallengeMode mode)
    {
        ChallengeRun.Begin(mode);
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
        SceneManager.LoadSceneAsync(next);
    }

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
        ActionButton(progress,"Next chapter",328,0,102,()=>{chapter++; Build();},false,102,"Round","arrow_right",chapter<6);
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
                tile.image.sprite = VillageArt.Load("level_tile_locked");
                continue;
            }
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

    void Modal(string title)
    {
        ResetPanel(ref dialog);
        dialog = Node(root,"Dialog",0,0,720,1100);
        Dim(dialog);
        Face("Ribbon",dialog,0,423,646,280);
        Label(dialog,title,0,458,43,388,Gold);
    }

    void Daily()
    {
        Modal(L("Daily challenge","Thử thách ngày"));
        Picture(dialog,"special_pumpkin_bomb",0,214,212);
        Label(dialog,L("Weekly wins  ","Thắng tuần  ")+Progress.WeeklyWins+" / "+Progress.WeeklyTarget,0,43,36);
        ActionButton(dialog,Progress.DailyReady ? L("Claim gift","Nhận quà") : L("Claimed","Đã nhận"),0,-88,495,()=>{Progress.ClaimDaily();Daily();}).interactable = Progress.DailyReady;
        ActionButton(dialog,L("Play level ","Chơi màn ")+Progress.DailyLevel,0,-225,515,()=>Launch(Progress.DailyLevel),true);
        ActionButton(dialog,L("Back","Quay lại"),0,-373,309,Build);
    }

    void Collection()
    {
        var p = Progress.Current;
        Modal(L("Ghost album","Bộ sưu tập ma"));
        Label(dialog,L("Tokens  ","Thẻ  ")+p.tokens+"     "+L("Coins  ","Xu  ")+p.coins,0,285,28);
        var names = Companions;
        for (int i=0;i<6;i++)
        {
            int index=i;
            bool unlocked = (p.albumMask & (1<<i)) != 0;
            ActionButton(dialog,names[i]+(unlocked ? "  +" : ""),i%2==0?-154:154,164-i/2*117,283,()=>{Progress.Unlock(index);Collection();},unlocked).interactable = !unlocked;
        }
        Label(dialog,L("Unlock • 4 tokens + 60 coins","Mở khóa • 4 thẻ + 60 xu"),0,-139,24,604,Gold);
        Label(dialog,L("Achievements  ","Thành tích  ")+p.AchievementCount+" / 36",0,-193,28);
        Label(dialog,L("Best score  ","Kỷ lục  ")+p.bestScore,0,-258,28);
        ActionButton(dialog,L("Back","Quay lại"),0,-385,308,Build);
    }

    void Settings()
    {
        Modal(game ? L("Paused","Tạm dừng") : L("Settings","Cài đặt"));
        string[] keys = {"Music","Sound","Haptic","ReducedMotion","Language"};
        string[] names = {L("Music","Nhạc"),L("Sound","Âm thanh"),L("Haptic","Rung"),L("Reduced motion","Giảm chuyển động"),"English / Tiếng Việt"};
        for (int i=0;i<keys.Length;i++)
        {
            string key = keys[i];
            bool on = PlayerPrefs.GetInt(key,i<3 ? 1:0)==1;
            string suffix = i==4 ? "" : on ? L("   On","   Bật") : L("   Off","   Tắt");
            ActionButton(dialog,names[i]+suffix,0,267-114*i,550,()=>{
                PlayerPrefs.SetInt(key,on ? 0 : 1);
                PlayerPrefs.Save();
                if (key=="Music" && GameObject.Find("Music") is GameObject player) player.GetComponent<AudioSource>().volume = on ? 0 : 1;
                if (key=="Sound") SoundBase.Instance.GetComponent<AudioSource>().volume = on ? 0 : 1;
                Progress.Save();
                Settings();
            });
        }
        ActionButton(dialog,game ? L("Resume","Tiếp tục") : L("Done","Xong"),0,-307,509,()=>{
            if (game) settings.gameObject.SetActive(false);
            Build();
        },true);
        if (game) ActionButton(dialog,ChallengeRun.Active ? L("Exit","Thoát") : L("Save & exit","Lưu và thoát"),0,-425,398,()=>{
            if (!ChallengeRun.Active)
            {
                var old = Progress.Current.session;
                Progress.Capture(true);
                if (!Progress.SaveOk || old == Progress.Current.session)
                {
                    Label(dialog,L("Cannot save yet. Resume and retry.","Chưa thể lưu. Chơi tiếp rồi thử lại."),0,337,23,660,Gold);
                    return;
                }
            }
            settings.gameObject.SetActive(false);
            Go("menu");
        });
        else Label(dialog,L("Offline   •   Saves on this device","Ngoại tuyến   •   Lưu trên thiết bị"),0,-424,24);
    }

    void LateUpdate()
    {
        if (loading) return;
        if (mascot && !Reduced) mascot.anchoredPosition = new Vector2(mascot.anchoredPosition.x,mascotY+Mathf.Sin(Time.unscaledTime*2f)*10f);
        if (lives && previousLives != InitScript.Lifes)
            lives.text = (previousLives = InitScript.Lifes)+" / "+InitScript.CapOfLife;
        if (mascot && !Reduced)
            for (int i=0;i<4;i++)
                orbit[i].anchoredPosition = home[i] + Vector2.up * (8*Mathf.Sin(Time.unscaledTime*1.6f+i));
        if (game) RefreshGame();
    }
}

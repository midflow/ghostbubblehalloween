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
    static readonly Color Ink = new(.105f,.055f,.24f,.96f);
    static readonly Color Plum = new(.32f,.15f,.58f);
    static readonly Color Gold = new(1f,.78f,.24f);
    static readonly Color Mint = new(.29f,.95f,.77f);
    static readonly Color Cream = new(1f,.95f,.84f);
    static readonly string[] Companions = {"Boo","Luna","Pumpkin Jack","Ember","Frosty","Shadow"};
    static readonly string[] Chapters = {"Pumpkin Village","Moonlight Forest","Ghost Mansion","Witch's Candleworks","Stone Graveyard","Haunted Clocktower","Forbidden Library"};
    static bool Vietnamese => PlayerPrefs.GetInt("Language") == 1;
    static string L(string en, string vi) => Vietnamese ? vi : en;
    static bool Reduced => PlayerPrefs.GetInt("ReducedMotion") == 1;
    RectTransform root, page, dialog, mascot;
    Font font;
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
        if (scene.name is "menu" or "map" or "game")
            if (VillageArt.Load("shooter_pumpkin") != null && VillageArt.Load("Night") != null)
            GameObject.Find("Canvas").AddComponent<VillageScreen>();
    }

    void Start()
    {
        scene = gameObject.scene.name;
        cam = Camera.main;
        canvas = GetComponent<Canvas>();
        font = Resources.Load<Font>("Village/BeVietnamPro-ExtraBold");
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

    Image Plate(Transform parent,float x,float y,float w,float h,Color color)
    {
        var img = Node(parent,"Plate",x,y,w,h).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    Text Label(Transform parent,string value,float x,float y,int size,float width=660,Color? color=null,float height=0)
    {
        var label = Node(parent,"Label",x,y,width,height>0 ? height : size*1.65f).gameObject.AddComponent<Text>();
        label.font = font;
        label.alignment = TextAnchor.MiddleCenter;
        label.fontSize = size;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = Mathf.Min(20,size);
        label.resizeTextMaxSize = size;
        label.text = value;
        label.color = color ?? Cream;
        label.raycastTarget = false;
        var shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(.08f,.02f,.18f,.8f);
        shadow.effectDistance = new Vector2(0,-Mathf.Max(2,size/18));
        return label;
    }

    UiButton ActionButton(Transform parent,string caption,float x,float y,float width,Action click,bool primary=false,float h=94)
    {
        var host = Node(parent,caption,x,y,width,h);
        Plate(host,0,-6,width,h,primary ? new Color(.55f,.16f,.06f) : Ink);
        var face = Plate(host,0,0,width,h,primary ? new Color(.99f,.48f,.09f) : Plum);
        face.raycastTarget = true;
        var b = host.gameObject.AddComponent<UiButton>();
        b.targetGraphic = face;
        b.onClick.AddListener(() => {
            if (loading) return;
            DrawLine.CancelAim();
            if (SoundBase.Instance) SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot(SoundBase.Instance.click,.5f);
            click();
        });
        Label(host,caption,0,2,primary ? 38 : 29,width-18);
        return b;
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
        ResetPanel(ref page);
        ResetPanel(ref dialog);
        page = Node(root,"Page",0,0,800,1280);
        if (game) { Hud(); return; }
        if (scene == "map") { Map(); return; }
        Label(page,"GHOST",0,434,118,760);
        Label(page,"BUBBLE",0,310,148,770,Gold);
        Label(page,"H A L L O W E E N",0,197,37,700);
        mascotY = -10;
        mascot = Picture(page,"character_boo_happy",0,mascotY,354).rectTransform;
        Picture(page,"bubble_green_leaf",-225,90,113);
        Picture(page,"bubble_red_heart",224,-80,143);
        Picture(page,"bubble_blue_moon",-212,-123,154);
        Picture(page,"bubble_purple_star",224,97,105);
        ActionButton(page,L("Play","Chơi"),0,-277,456,()=>Go("map"),true,117);
        if (Progress.CanResume)
            ActionButton(page,L("Resume","Chơi tiếp"),-112,-413,353,()=>Progress.Resume());
        #if UNITY_EDITOR || DEVELOPMENT_BUILD
        ActionButton(page,L("Modes","Chế độ"),Progress.CanResume ? 262 : 0,-413,Progress.CanResume ? 184 : 378,Modes);
#endif
        ActionButton(page,L("Settings","Cài đặt"),-163,-554,305,Settings);
        ActionButton(page,L("Collection","Bộ sưu tập"),163,-554,305,Collection);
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
        var shade = Plate(root,0,0,4000,4000,Ink);
        shade.raycastTarget = true;
        Picture(root,"character_boo_happy",0,80,240);
        Label(root,L("Loading…","Đang tải…"),0,-100,38);
        SceneManager.LoadSceneAsync(next);
    }

    void Map()
    {
        var profile = Progress.Current;
        Label(page,Chapters[chapter],0,510,60,725,Gold);
        Label(page,L("Chapter ","Chương ")+(chapter+1)+"     •     "+profile.Stars+L(" stars"," sao"),0,430,31);
        int first = chapter*15+1;
        for (int i=0;i<15 && first+i<=LevelData.CampaignLength;i++)
        {
            int n = first+i;
            int row = i/3;
            int col = row%2==0 ? i%3 : 2-i%3;
            float x = (col-1)*202 + 35*Mathf.Sin(row*1.6f);
            float y = 304-row*145;
            bool complete = PlayerPrefsMapProgressManager.IsCompleted(n);
            bool active = n==1 || complete || PlayerPrefsMapProgressManager.IsCompleted(n-1);
            var b = ActionButton(page,n.ToString(),x,y,126,()=>Launch(n),active && !complete,104);
            b.interactable = active;
            if (complete) Label(b.transform,new string('*',PlayerPrefs.GetInt($"Level.{n:000}.StarsCount")),0,-38,26,114,Gold);
        }
        if (chapter>0) ActionButton(page,"<",-321,428,96,()=>{chapter--; Build();});
        if (chapter<6) ActionButton(page,">",321,428,96,()=>{chapter++; Build();});
        ActionButton(page,L("Home","Trang chủ"),-241,-471,214,()=>Go("menu"));
        ActionButton(page,L("Daily","Hằng ngày"),0,-471,220,Daily);
        ActionButton(page,L("Collection","Bộ sưu tập"),241,-471,220,Collection);
        Label(page,L("Lives  ","Mạng  ")+InitScript.Lifes+" / "+InitScript.CapOfLife+"       "+L("Coins  ","Xu  ")+profile.coins+"       "+L("Gems  ","Ngọc  ")+InitScript.Gems,0,-580,28);
    }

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
        var shade = Plate(dialog,0,0,4000,4000,new Color(.035f,.018f,.11f,.77f));
        shade.raycastTarget = true;
        Plate(dialog,0,0,710,1020,Plum);
        Plate(dialog,0,0,696,1006,Ink);
        Label(dialog,title,0,391,48,640,Gold);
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
        if (game) RefreshGame();
    }
}

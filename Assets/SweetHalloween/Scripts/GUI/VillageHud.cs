using TMPro;
using UnityEngine;
using UnityEngine.UI;
using InitScriptName;
using GhostBubble;
using UiButton = UnityEngine.UI.Button;

public sealed partial class VillageScreen
{
    TextMeshProUGUI score, shots, objective, goalTitle;
    int goalIndex;
    readonly TextMeshProUGUI[] quantities = new TextMeshProUGUI[2];
    readonly UiButton[] slots = new UiButton[2];
    readonly Image[] icons = new Image[2];
    Transform win, lose, offer;
    PreTutorial tutorial;
    RectTransform hint, pouch;
    float previousShots;
    int previousScore, previousTargets, inventory;

    SpriteRenderer launcherView;
    RectTransform swapArea;

    SpriteRenderer seasonLine,seasonBoo,seasonGround;

    static void SkinFace(Image face,string slot)
    {
        if(AdventureArt.Current==SeasonWorld.Tet && slot=="hud_objective_pill") return;
        var art=SeasonSkin.Find(slot);
        if(!face || !art) return;
        if(face.TryGetComponent<UiButton>(out var button))
        {
            button.transition=Selectable.Transition.ColorTint;
            face.overrideSprite=null;
        }
        face.sprite=art;
        face.type=art.border==Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
        face.preserveAspect=false;
        face.pixelsPerUnitMultiplier=1.25f;
    }

    void InstallStage()
    {
        win = transform.Find("MenuComplete");
        lose = transform.Find("MenuGameOver");
        offer = transform.Find("MenuPreGameOver");
        tutorial = transform.Find("PreTutorial").GetComponent<PreTutorial>();
        var character = GameObject.Find("Character");
        if (character)
            foreach (var renderer in character.GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff = true;
        var swap = transform.Find("Swap reserve bubble");
        swapArea=swap as RectTransform;
        if (swap)
        {
            var old = swap.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (old) old.enabled = false;
            var reserveFace=Face("Capsule",swap,146,0,151,69);
            reserveFace.raycastTarget=true;
            if(AdventureArt.Current!=SeasonWorld.Tet && SeasonSkin.Find("swap")) reserveFace.color=Color.clear;
            var swapSkin=AdventureArt.Current==SeasonWorld.Tet?null:AdventureArt.Optional("swap");
            if(swapSkin) Picture(swap,"character_boo_happy",146,1,SeasonSkin.Active!=null?69:47).sprite=swapSkin;
            else if (!Glyph(swap,"swap",146,47))
                Label(swap,L("Swap","Đổi"),146,2,24,103);
        }
        game.scorePots=cam.GetComponentsInChildren<Pot>();
        System.Array.Sort(game.scorePots,(a,b)=>a.transform.position.x.CompareTo(b.transform.position.x));
        foreach (var pot in game.scorePots)
        {
            if (!pot.label) continue;
            pot.label.enabled = false;
            if(ThemeArt.Winter && game.scorePots.Length==5)
            {
                var mount=Node(pot.label.transform,"Depth",0,0,1,1);
                pot.Depth=mount.gameObject.AddComponent<CupDepth>();
                pot.Depth.InstallWinter(cam,System.Array.IndexOf(game.scorePots,pot));
                pot.Caption=Label(mount,"",0,0,43,140,Gold);
                pot.Bonus=Label(mount,"",0,93,56,230,Gold);
                pot.Bonus.raycastTarget=false;
                continue;
            }
            if(SeasonSkin.Active!=null && game.scorePots.Length==5)
            {
                var anchor=Node(pot.label.transform,"Depth",0,0,1,1);
                pot.Depth=anchor.gameObject.AddComponent<CupDepth>();
                pot.Depth.Install(cam,System.Array.IndexOf(game.scorePots,pot),SeasonSkin.Active);
                pot.Caption=Label(anchor,"",0,2,28,105,Color.white);
                pot.Bonus=Label(anchor,"",0,93,32,128,Gold);
                pot.Bonus.raycastTarget=false;
                continue;
            }
            foreach(string layer in new[]{"cup.back","cup.inner","cup.front","cup.base","cup.plate","cup.glow"})
            {
                var art=AdventureArt.Optional(layer);
                if(!art && layer!="cup.front") continue;
                var image=Picture(pot.label.transform,"score_cup_pumpkin",0,26,153);
                image.name=layer;
                if(art) { image.sprite=art; image.enabled=true; }
            }
            pot.Caption = Label(pot.label.transform,"",0,0,43,140,Gold);
            pot.Bonus = Label(pot.label.transform,"",0,93,56,230,Gold);
            pot.Bonus.raycastTarget=false;
        }
        var back = GameObject.Find("Background").GetComponent<SpriteRenderer>();
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sr.name is "Background" or "Gameplay backdrop band" or "Gameplay backdrop extension" or "back_for_ui")
                sr.enabled = false;
        if (GameObject.Find("CanvasMoves") is GameObject moves) Hide(moves);
        night = new GameObject("Village sky").AddComponent<SpriteRenderer>();
        night.transform.SetParent(cam.transform,false);
        night.transform.position = new Vector3(cam.transform.position.x,cam.transform.position.y,back.transform.position.z);
        night.sortingLayerID = back.sortingLayerID;
        night.sortingOrder = back.sortingOrder;
        night.sprite = VillageArt.Load("gameplay_pumpkin_village");
        // Optional world layers follow layout anchors and never own colliders.
        void Layer(string slot,Transform parent,float width,int order)
        {
            var art=AdventureArt.Optional(slot);
            if(!art) return;
            var layer=new GameObject(slot).AddComponent<SpriteRenderer>();
            layer.sprite=art;
            layer.transform.SetParent(parent,false);
            layer.transform.localScale=Vector3.one*(width/art.bounds.size.x);
            layer.sortingLayerID=1133925485;
            layer.sortingOrder=order;
        }
        Layer("next",game.boxSecond.transform,1,-2);
        if(SeasonSkin.Find("ground") is Sprite ground)
        {
            seasonGround=new GameObject("Pedestal").AddComponent<SpriteRenderer>();
            seasonGround.sprite=ground;
            seasonGround.sortingLayerID=night.sortingLayerID;
            seasonGround.sortingOrder=night.sortingOrder+1; // Below CanvasPots on Default.
            seasonGround.transform.SetParent(cam.transform,false);
        }
        if(game.scorePots.Length==5) Layer("ground.contact_shadow",game.scorePots[2].transform,cam.orthographicSize*2*cam.aspect,-5);
        Layer("walls",night.transform,night.sprite.bounds.size.x,-4);
        var shooter = new GameObject("Pumpkin launcher").AddComponent<SpriteRenderer>();
        launcherView=shooter;
        shooter.sprite = VillageArt.Load("shooter_pumpkin");
        shooter.sortingLayerID = 1133925485;
        shooter.sortingOrder = -1;
        // ART03 current_ball_center is in top-left pixels on an untrimmed 448px canvas.
        var center = AdventureArt.Current switch
        {
            "classic" => new Vector2(223,91),
            "halloween" => new Vector2(222,94),
            _ => new Vector2(225,74)
        };
        if(SeasonSkin.Active!=null) center=new Vector2(224,90);
        if(ThemeArt.Winter) center=new Vector2(225,105);
        var offset = ThemeArt.Winter || SeasonSkin.Active!=null || AdventureArt.Available
            ? new Vector3(224-center.x,center.y-224,0)*(1.83f/448)
            : Vector3.down*.59f;
        shooter.transform.position = game.boxCatapult.transform.position + offset;
        shooter.transform.localScale = Vector3.one * (1.83f / Mathf.Max(shooter.sprite.bounds.size.x,shooter.sprite.bounds.size.y));
        shooter.transform.SetParent(game.boxCatapult.transform,true);
        if(ThemeArt.Winter) ThemeArt.Gun(shooter);
        var boo = new GameObject("Boo").AddComponent<SpriteRenderer>();
        seasonBoo=boo;
        boo.sprite = VillageArt.Load("character_boo_happy");
        boo.sortingLayerID = shooter.sortingLayerID;
        boo.sortingOrder = -1;
        boo.transform.position = game.boxCatapult.transform.position + new Vector3(-2.35f,.28f,0);
        boo.transform.localScale = Vector3.one * (1.95f / boo.sprite.bounds.size.x);
        boo.transform.SetParent(game.boxCatapult.transform,true);
    }

    void Hud()
    {
        dry=lastWarning=displayedWave=-1;
        lastTurn=ChallengeRun.Resume?.sequence ?? -1;
        page.sizeDelta = Vector2.zero;
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        var top = Node(page,"Status",0,-69,800,114);
        top.anchorMin = top.anchorMax = new Vector2(.5f,1);
#if GB_QA05
        if(SeasonSkin.Active?.Preview==true && !SeasonSkin.Find("stage"))
            Label(top,"QA PREVIEW • "+SeasonSkin.Active.Data.id,0,69,19,520,Gold).raycastTarget=false;
#endif
        var header=AdventureArt.Optional("hud");
        if(header) Picture(top,"character_boo_happy",0,0,800).sprite=header;
        if(SeasonSkin.Find("hud_top_bar"))
        {
            var headerFace=Node(top,"Season HUD",-111,0,580,106).gameObject.AddComponent<Image>();
            SkinFace(headerFace,"hud_top_bar");
            headerFace.raycastTarget=false;
        }
        bool classic = LevelData.mode != ModeGame.Rounded;
        bool boss=ChallengeRun.Mode==ChallengeMode.Boss;
        if (boss)
        {
            lastArmor=lastLife=-1;
            life=BossMeter(top,33,"button_primary_orange");
            armorFill=BossMeter(top,-33,"button_secondary_purple");
            armorText=Label(top,"",-193,-33,30,345,Color.white);
        }
        bool flame=ChallengeRun.Tactics?.Mode==ChallengeMode.Rescue;
        if (flame) FlameMeter(top);
        var goalFace = boss || flame ? null : Face("Capsule",top,-273,0,244,99);
        if(goalFace && SeasonSkin.Find("hud_top_bar")) goalFace.color=Color.clear;
        if (!boss && !flame) Picture(top,ChallengeRun.Active ? ModeIcon() : classic ? "star_gold" : "character_boo_happy",-344,0,61);
        string goal = ChallengeRun.Active ? ChallengeRun.Mode switch
        {
            ChallengeMode.Rescue => L("Rescue","Cứu ma"),
            ChallengeMode.Precision => L("Precision","Chính xác"),
            ChallengeMode.Boss => L("Boss HP","Máu trùm"),
            ChallengeMode.TimeAttack => L("Timed","Đua giờ"),
            ChallengeMode.ClearAll => L("Clear","Dọn sạch"),
            ChallengeMode.Endless => L("Wave ","Đợt ")+ChallengeRun.Wave,
            _ => L("Endless","Vô tận")
        } :
            classic ? L("Stars","Thu sao") : L("Rescue","Cứu Boo");
        goalTitle = boss ? Label(top,goal,-275,33,30,158) : Label(top,goal,-242,2,28,136,Gold);
        if (flame) goalTitle.gameObject.SetActive(false);
        var goals = game.creatorBall.Board.Stage.Goals;
        if (!ChallengeRun.Active && goals.Count > 1)
        {
            goalFace.raycastTarget = true;
            var cycle = goalFace.gameObject.AddComponent<UiButton>();
            cycle.targetGraphic = goalFace;
            cycle.onClick.AddListener(()=>{
                DrawLine.CancelAim();
                goalIndex = (goalIndex+1)%goals.Count;
                previousTargets = -1;
            });
        }
        score = Label(top,"",boss?90:flame?74:-72,flame?-26:0,flame?26:34,155);
        if (flame) Picture(top,"character_boo_happy",39,25,48);
        else if (!boss) SkinFace(Face("Capsule",top,89,0,155,82),"hud_objective_pill");
        objective = boss ? Label(top,"",-112,33,32,160) : Label(top,"",flame?108:89,flame?25:1,29,flame?90:118,Mint);
        if (ChallengeRun.Mode==ChallengeMode.Endless) objective.rectTransform.sizeDelta=new Vector2(129,54);
        if(AdventureArt.Current!=SeasonWorld.Tet && SeasonSkin.Find("btn_pause"))
        {
            SkinFace(ActionButton(top,"",337,0,102,PauseGame,false,102,"Round").image,"btn_pause");
            SkinFace(ActionButton(top,"",224,0,96,()=>Brief(false),false,96,"Round").image,"btn_help");
        }
        else
        {
            ActionButton(top,L("Pause","Tạm dừng"),337,0,102,PauseGame,false,102,"Round","pause");
            if(AdventureArt.Available) IconAction(top,"icon_info",224,0,96,()=>Brief(false));
            else ActionButton(top,"!",224,0,96,()=>Brief(false),false,96,"Round");
        }
        var bottom = pouch = Node(page,"Pouch",0,78,800,114);
        bottom.anchorMin = bottom.anchorMax = new Vector2(.5f,0);
        if(game.scorePots!=null)
            foreach(var pot in game.scorePots)
                if(pot && pot.Depth) pot.Depth.Fit(launcherView,bottom,swapArea);
        var moves=Face("Capsule",bottom,-257,0,265,103);
        if(AdventureArt.Available) Style(moves,"hud_moves_counter");
        SkinFace(moves,ChallengeRun.Survival || ChallengeRun.Timed ? "timer_pill":"ammo_badge");
        shots = Label(bottom,"",-257,1,30,191,Gold);
        if (!ChallengeRun.Active)
            SkinFace(ActionButton(bottom,"+",331,0,114,OpenMagic,false,114,"Round","plus").image,"booster_slot_plus");
        for (int i=0;i<2;i++)
        {
            int slot=i;
            slots[i] = ActionButton(bottom,"",i==0?-25:168,0,189,()=>game.ToggleSpecial(slot),false,108);
            icons[i] = Picture(slots[i].transform,i==0?"special_pumpkin_bomb":"special_witch_rocket",-15,0,93);
            quantities[i] = Label(slots[i].transform,"",55,-17,26,39,Gold);
        }
        hint = Node(page,"Aim tip",0,219,760,151);
        Face("Capsule",hint,0,0,791,166).raycastTarget = true;
        string tip = Mechanic();
        Label(hint,tip,-67,0,27,525,Cream,109).textWrappingMode = TextWrappingModes.Normal;
        ActionButton(hint,"OK",286,0,137,()=>tutorial.Stop(),true);
        if (ChallengeRun.Mode == ChallengeMode.Rescue)
        {
            game.creatorBall.Board.GhostFreed -= FlyGhost;
            game.creatorBall.Board.GhostFreed += FlyGhost;
        }
        previousScore = previousTargets = inventory = -1;
        previousShots = -1;
        RefreshGame();
    }

    bool introduced;
    RectTransform instruction, callout;
    int shownTurn=-1, shownSeconds=-1;
    float hideAt, hideCall;
    Image pumpkin,king;
    const int MeterWidth=354;
    Image life,armorFill;
    TextMeshProUGUI armorText, floodText;
    int lastArmor=-1, peakArmor=1, dry=-1, lastRows;

    Image flameFill;
    RawImage seasonalFlame;
    TextMeshProUGUI flameCount;
    int lastFlame=-1;
    void FlameMeter(RectTransform top)
    {
        lastFlame=-1;
        var track=Face("Capsule",top,-194,0,405,100);
        track.raycastTarget=false;
        if(SeasonSkin.Find("flame_normal"))
        {
            // The supplied badge also shows a static example gauge. Only draw
            // the icon portion alongside the live counter and actual fuse.
            SkinFace(track,"hud_objective_pill");
            seasonalFlame=Node(track.transform,"Flame state",-149,0,58,64).gameObject.AddComponent<RawImage>();
            seasonalFlame.uvRect=new Rect(16f/256,20f/96,56f/256,58f/96);
            seasonalFlame.raycastTarget=false;
        }
        else if(AdventureArt.Available) Picture(track.transform,"icon_flame",-142,1,58);
        flameFill=Picture(track.transform,"button_primary_orange",24,-19,1);
        flameFill.preserveAspect=false;
        if(seasonalFlame) flameFill.useSpriteMesh=false;
        flameFill.rectTransform.sizeDelta=new Vector2(266,34);
        flameFill.type=Image.Type.Filled;
        flameFill.fillMethod=Image.FillMethod.Horizontal;
        flameFill.fillOrigin=(int)Image.OriginHorizontal.Left;
        flameCount=Label(track.transform,"",24,18,31,268);
    }

    System.Collections.IEnumerator FlamePulse(RectTransform item,int value,float size)
    {
        float began=Time.unscaledTime;
        yield return null;
        while(item && lastFlame==value && !Reduced)
        {
            float t=(Time.unscaledTime-began)/.54f;
            if(t>=1) break;
            item.localScale=Vector3.one*(1+size*Mathf.Sin(Mathf.PI*t));
            yield return null;
        }
        if(item) item.localScale=Vector3.one;
    }

    void RefreshFlame(ModeTactics rule)
    {
        if (!flameFill || lastFlame==rule.Fuse) return;
        int left=rule.Fuse;
        bool low=left<=2;
        flameFill.fillAmount=Mathf.Clamp01((float)left/rule.MaxFuse);
        if(AdventureArt.Available) flameFill.sprite=AdventureArt.Get("hud_flame_meter_fill_"+(low?"critical":left*2<=rule.MaxFuse?"warning":"safe"));
        if(seasonalFlame)
        {
            seasonalFlame.texture=SeasonSkin.Find(left==0?"flame_empty":low?"flame_warning":"flame_normal").texture;
            if(seasonBoo) seasonBoo.sprite=SeasonSkin.Find(low?"boo_worried":"mascot");
        }
        flameFill.color=low ? new Color(1,.32f,.23f) : Color.white;
        flameCount.text=L("Flame ","Lửa ")+left+"/"+rule.MaxFuse+L(" turns"," lượt");
        flameCount.color=low ? new Color(1,.55f,.34f) : Gold;
        bool warn=!low && left*2<=rule.MaxFuse;
        if(lastFlame<0 && left>2) Alert(L("Rescue a ghost to refill","Cứu ma để hồi lửa"));
        if (lastFlame>=0 && left>0 && !ChallengeRun.Finished)
        {
            if (left>lastFlame) Alert(L("Flame refilled!","Lửa đã hồi đầy!"));
            else if(warn) Alert(L("Rescue within ","Cứu ma trong ")+left+L(" turns"," lượt"));
            else if (low)
            {
                Alert(left==1 ? L("Rescue now or lose!","Cứu ma ngay kẻo thua!") :
                    L("2 turns to rescue!","Còn 2 lượt cứu ma!"),true);
#if UNITY_ANDROID && !UNITY_EDITOR
                if (lastFlame>2 && PlayerPrefs.GetInt("Haptic",1)!=0) Handheld.Vibrate();
#endif
            }
        }
        if(!Reduced && left>0 && (low || warn || lastFlame>=0 && left>lastFlame))
            StartCoroutine(FlamePulse(flameCount.rectTransform,left,low?.14f:.07f));
        if(lastFlame>=0 && (low || left>lastFlame))
            AdventureFx.Accent(left==0?"flame_out":low?"flame_low":"chain_reaction",new Vector2(-185,root.sizeDelta.y*.4f));
        lastFlame=left;
#if DEVELOPMENT_BUILD
        Debug.Log($"GB_FLAME stage={ChallengeRun.Wave} left={left} max={rule.MaxFuse}");
#endif
    }

    Image BossMeter(RectTransform parent,int y,string sprite)
    {
        var track=Face("Capsule",parent,-193,y,400,61);
        track.raycastTarget=false;
        string kind=y>0?"hud_boss_health_":"hud_boss_armor_";
        if(AdventureArt.Available) Style(track,kind+"track");
        if(y>0) SkinFace(track,"boss_hp_bar");
        if(y<0 && SeasonSkin.Find("boss_armor_icon") is Sprite shield)
            Picture(track.transform,"character_boo_happy",-172,0,42).sprite=shield;
        var fill=Picture(track.transform,AdventureArt.Available?kind+"fill":sprite,0,0,1);
        fill.preserveAspect=false;
        fill.rectTransform.sizeDelta=new Vector2(MeterWidth,51);
        fill.type=Image.Type.Filled;
        fill.fillMethod=Image.FillMethod.Horizontal;
        fill.fillOrigin=(int)Image.OriginHorizontal.Left;
        return fill;
    }
    int lastLife=-1;
    TextMeshProUGUI bankText;
    LineRenderer leftRail,rightRail;
    Collider2D leftWall,rightWall;

    // A vertical restart replaces the HUD page but keeps the game transform.
    public static LineRenderer EnsureRail(Transform owner, Transform balls, string wallName)
    {
        string id=wallName+" amber edge";
        var existing=owner.Find(id);
        if (existing && existing.TryGetComponent<LineRenderer>(out var cached)) return cached;
        var line=new GameObject(id).AddComponent<LineRenderer>();
        line.transform.SetParent(owner,false);
        line.sharedMaterial=balls.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
        line.sortingOrder=280;
        line.positionCount=2;
        line.widthMultiplier=.035f;
        line.startColor=new Color(1,.45f,.08f,.76f);
        line.endColor=new Color(1,.83f,.25f,.94f);
        return line;
    }

    void ShowIntro()
    {
        if (!leftWall) leftWall=GameObject.Find("LeftBorder").GetComponent<Collider2D>();
        if (!rightWall) rightWall=GameObject.Find("RightBorder").GetComponent<Collider2D>();
        leftRail=EnsureRail(game.transform,game.Balls,"LeftBorder");
        rightRail=EnsureRail(game.transform,game.Balls,"RightBorder");
        instruction=Node(page,"Opening tip",0,-185,730,158);
        instruction.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
        var tip=Face("Capsule",instruction,0,0,735,175);
        tip.raycastTarget=false;
        if(SeasonSkin.Find("hud_top_bar"))
        {
            SkinFace(tip,"hud_top_bar");
            instruction.anchoredPosition=Vector2.down*125;
            tip.rectTransform.sizeDelta=new Vector2(706,125);
        }
        string text=Mechanic();
        if (ChallengeRun.Mode==ChallengeMode.Endless && ChallengeRun.Wave>1 && ChallengeRun.Resume==null)
        {
            text=L("Wave ","Đợt ")+(ChallengeRun.Wave-1)+L(" cleared!\n"," đã qua!\n")+WaveGoal();
#if DEVELOPMENT_BUILD
            Debug.Log($"GB_WAVE_CLEAR wave={ChallengeRun.Wave-1} count={ChallengeRun.PreviousCleared} target={ChallengeRun.PreviousTarget} score={ChallengeRun.TotalScore}");
#endif
        }
        if (ChallengeRun.Mode==ChallengeMode.Boss)
            Picture(instruction,"special_pumpkin_bomb",-260,0,98);
        bool isBoss=ChallengeRun.Mode==ChallengeMode.Boss;
        var copy=Label(instruction,text,isBoss?50:0,0,28,isBoss?485:564,Cream,96);
        copy.textWrappingMode=TextWrappingModes.Normal;
        hideAt=Time.time+Mathf.Clamp(text.Length/19f,3.5f,8f);
        if (ChallengeRun.Needed>0)
        {
            pumpkin=Picture(score.transform,"special_pumpkin_bomb",-47,0,51);
            score.rectTransform.anchoredPosition+=Vector2.right*16;
            score.rectTransform.sizeDelta=new Vector2(90,52);
        }
        if (ChallengeRun.Mode==ChallengeMode.Boss)
        {
            king=Picture(pouch,"special_pumpkin_bomb",324,20,72);
            king.sprite=AdventureArt.Optional("boss") ?? king.sprite;
            if(SeasonSkin.Active!=null && ChallengeRun.Tactics!=null)
            {
                king.rectTransform.anchoredPosition=new Vector2(329,33);
                king.rectTransform.sizeDelta=Vector2.one*48;
            }
        }
        if (ChallengeRun.Survival)
        {
            floodText=Label(pouch,"",321,0,25,142,Gold,103);
            floodText.textWrappingMode=TextWrappingModes.Normal;
            lastRows=ChallengeRun.Pressure.rows;
        }
        if (ChallengeRun.Mode==ChallengeMode.Precision)
        {
            callout=Node(page,"Bank direction",0,-42,370,104);
            callout.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            Face("Capsule",callout,0,0,392,110).raycastTarget=false;
            bankText=Label(callout,"",0,0,47,299,Gold);
        }
        RefreshSigns();
#if DEVELOPMENT_BUILD
        Debug.Log($"GB_HINT live=True left={leftWall.bounds.max.x} right={rightWall.bounds.min.x}");
#endif
    }

    void RefreshSigns()
    {
        if (!leftRail) return;
        float low=game.boxCatapult.transform.position.y;
        float high=cam.ViewportToWorldPoint(new Vector3(.5f,.9f,0)).y;
        void Edge(LineRenderer line,float x)
        {
            line.SetPosition(0,new Vector3(x,low,-.4f));
            line.SetPosition(1,new Vector3(x,high,-.4f));
        }
        Edge(leftRail,leftWall.bounds.max.x);
        Edge(rightRail,rightWall.bounds.min.x);
        bool ready=game.Session.Phase==ShotPhase.Ready;
        if (instruction && (Time.time>=hideAt || !ready || dialog || ChallengeRun.Finished))
            Destroy(instruction.gameObject);
        if (callout && (Time.time>=hideCall || !ready || dialog)) callout.gameObject.SetActive(false);
        if (ChallengeRun.Timed && shownSeconds!=ChallengeRun.Pressure.Seconds)
        {
            shownSeconds=ChallengeRun.Pressure.Seconds;
            score.text=$"{shownSeconds/60:00}:{shownSeconds%60:00}";
            score.color=shownSeconds<=10 ? new Color(1,.39f,.19f) : Gold;
            if (shownSeconds is >0 and <=5 && Time.timeScale>0 && SoundBase.Instance)
                AdventureFx.Cue(SoundBase.Instance.click);
            if (shownSeconds<=5 && !Reduced) StartCoroutine(PopIn(score.rectTransform,0));
        }
        if (armorFill && lastArmor!=game.creatorBall.Board.ArmorLayers)
        {
            int layers=game.creatorBall.Board.ArmorLayers;
            peakArmor=Mathf.Max(peakArmor,layers);
            armorFill.fillAmount=(float)layers/peakArmor;
            armorText.text=L("Armor ","Giáp ")+layers+(ChallengeRun.Tactics==null ?
                L(" • Bonus"," • Thưởng") : L(" • Break all"," • Phá hết"));
            if (lastArmor>=0 && layers!=lastArmor)
                Alert(layers==0 ? L("Armor broken!","Đã phá hết giáp!") :
                    L("Armor ","Giáp ")+(layers>lastArmor ? "+" : "")+(layers-lastArmor),layers>lastArmor);
            if(lastArmor>layers) AdventureFx.Accent("armor_break",new Vector2(-193,root.sizeDelta.y*.41f));
            lastArmor=layers;
#if DEVELOPMENT_BUILD
            Debug.Log($"GB_ARMOR layers={layers} peak={peakArmor}");
#endif
        }
        if (king && lastLife!=ChallengeRun.Progress)
        {
            if(lastLife>=0 && lastLife<ChallengeRun.Progress)
                AdventureFx.Accent(ChallengeRun.Progress>=ChallengeRun.Target?"boss_defeat":"boss_hit",new Vector2(-193,root.sizeDelta.y*.44f));
            lastLife=ChallengeRun.Progress;
            life.fillAmount=Mathf.Clamp01(1f-(float)lastLife/ChallengeRun.Target);
#if DEVELOPMENT_BUILD
            Debug.Log($"GB_BOSS damage={lastLife} target={ChallengeRun.Target} width={life.rectTransform.rect.width*life.fillAmount:F1}");
#endif
            if (lastLife>0 && !Reduced)
            {
                StartCoroutine(PopIn(king.rectTransform,0));
                for (int i=-1;i<=1;i++)
                {
                    var spark=Picture(pouch,i==0?"character_boo_happy":"star_gold",324,20,48);
                    StartCoroutine(Sparkle(spark.rectTransform,new Vector2(324,20),new Vector2(i*65-47,180-40*i*i)));
                }
            }
        }
        if (!ready || shownTurn==game.Session.Sequence || ChallengeRun.Finished) return;
        shownTurn=game.Session.Sequence;
        if (pumpkin)
        {
            score.text=ChallengeRun.Lanterns+"/"+ChallengeRun.Needed;
            score.color=ChallengeRun.Lanterns==ChallengeRun.Needed ? Mint : Gold;
            if (!Reduced && shownTurn>0) StartCoroutine(PopIn(pumpkin.rectTransform,0));
        }
        if (callout)
        {
            bankText.text=ChallengeRun.NextWall==0 ? L("FREE","TỰ DO") : TacticStatus();
            bankText.color=ChallengeRun.NextWall==0 ? Mint : Gold;
            hideCall=Time.time+2.1f;
            callout.gameObject.SetActive(true);
#if DEVELOPMENT_BUILD
            Debug.Log($"GB_DIRECTION turn={shownTurn+1} prompt={bankText.text}");
#endif
            if (!Reduced) StartCoroutine(PopIn(callout,0));
        }
    }
    bool Freeze()
    {
        if (dialog || !settings || GamePlay.Instance.GameStatus != GameState.Playing) return false;
        settings.ShowSettings(settings.gameObject);
        return true;
    }

    void PauseGame()
    {
        if (Freeze()) PauseMenu();
    }

    string Mechanic()
    {
        if (ChallengeRun.Mode==ChallengeMode.Endless)
            return WaveGoal()+L("\n3 hits in a row earn +1 shot once. Hit the rune for a spell.",
                "\n3 cú phá liên tiếp tặng 1 lượt, một lần mỗi đợt. Bắn vào dấu phép để kích hoạt.");
        string text=RulesText();
        if (ChallengeRun.Needed==0 || ChallengeRun.Mode==ChallengeMode.Boss) return text;
        if (ChallengeRun.Tactics?.Mode==ChallengeMode.Rescue) return text+L(" Light 3 pumpkins."," Thắp 3 bí ngô.");
        return text+L(" Light "," Thắp ")+ChallengeRun.Needed+
            L(" pumpkins, one per damaging shot."," bí ngô, mỗi cú phá bóng thắp một quả.");
    }

    internal void WaveCleared(System.Action advance)
    {
        loading=true;
        StartCoroutine(WaveBreak(advance));
    }

    System.Collections.IEnumerator WaveBreak(System.Action advance)
    {
        int wave=ChallengeRun.Wave;
        yield return new WaitForSecondsRealtime(.85f);
        Modal(L("Wave cleared!","Vượt đợt!"));
        Picture(dialog,"score_cup_pumpkin",0,181,206);
        Label(dialog,L("Wave ","Đợt ")+wave,0,34,45,510,Gold);
        Label(dialog,ChallengeRun.PreviousCleared+L(" popped • "," bóng • ")+ChallengeRun.TotalScore+L(" points"," điểm"),0,-61,32,560);
        Label(dialog,L("Next wave  ","Đợt kế tiếp  ")+(wave+1),0,-215,38,540,Mint);
        Cheer();
        Celebrate();
#if DEVELOPMENT_BUILD
        Debug.Log($"GB_WAVE_BREAK wave={wave} score={ChallengeRun.TotalScore}");
#endif
        yield return new WaitForSecondsRealtime(2.35f);
        advance();
    }

    string WaveGoal() => L("Pop ","Phá ")+ChallengeRun.Target+L(" bubbles in at least "," bóng trong ít nhất ")+
        ChallengeRun.Needed+L(" damaging shots"," cú phá bóng")+WavePressure();

    string WavePressure()
    {
        int every=ChallengeRun.DropEvery;
        if (every==0) return ChallengeRun.Wave>2 ? L(" • Bonus bomb"," • Thưởng bom") : "";
        if (every==1) return L(" • Ice! Each miss drops the board."," • Băng! Trượt là bàn hạ.");
        return L(" • Drop every "," • Bàn hạ sau ")+every+L(" misses"," lần trượt");
    }

    string RulesText()
    {
        if (ChallengeRun.Mode==ChallengeMode.Boss)
            return (ChallengeRun.Tactics!=null ?
                L("Drain HP and break all armor. Match beside blue 2 or 1.","Hạ máu và phá hết giáp. Ghép cạnh bóng xanh số 2 hoặc 1.") :
                L("Drain HP. Break blue armor for +3 damage.","Hạ máu trùm. Phá giáp xanh để gây thêm 3 sát thương."))+
                L(" Light 3 pumpkins with 3 hits."," Đánh trúng 3 lần để thắp 3 bí ngô.");
        var rule=ChallengeRun.Tactics;
        if (rule!=null)
        {
            if (rule.Mode==ChallengeMode.Rescue)
                return L("Each shot costs 1 flame. Hit II to save 1. Rescue to refill. Zero ends the run.",
                    "Mỗi cú mất 1 lửa. Phá II giữ 1 lượt. Cứu ma hồi đầy. Hết lửa là thua.");
            return L("Get 6 stars. On marked turns hit the named wall first. ",
                     "Thu 6 sao. Lượt có dấu phải dội đúng tường trước. ")+
                (rule.Elite ? L("No mistakes!","Sai là thua!") : L("One slip allowed.","Được sai 1 lần."));
        }
        if (game && game.Cup is CampaignCup cup)
        {
            if (cup.Earned) return L("Win to claim the cup!","Thắng để nhận cúp!");
            if (game.Session.Sequence>=cup.Deadline) return L("Cup missed. You can still win!","Lỡ cúp rồi. Bạn vẫn có thể thắng!");
            string action=cup.Bank ? L("Bank right","Dội phải") : cup.Orbit ?
                L("Switch aim left/right","Đổi hướng trái/phải") : L("Cast spells","Dùng phép");
            return L("Bonus cup • ","Cúp phụ • ")+action+" "+cup.Count+"/"+cup.Target+
                L(" by shot "," trước khi hết lượt ")+cup.Deadline;
        }
        return BasicMechanic();
    }

    string BasicMechanic() => ChallengeRun.Mode switch
    {
        ChallengeMode.TimeAttack => L("Clear every bubble before zero. Pop a gold star for +4s, up to +12s.",
            "Dọn sạch trước khi hết giờ. Phá sao vàng để thêm 4 giây, tối đa 12 giây."),
        ChallengeMode.ClearAll when ChallengeRun.SeasonStage is 1 or 4 =>
            L("Clear the board. Tap the arrows by the shooter to swap colors.",
              "Dọn sạch bàn. Chạm mũi tên cạnh súng để đổi màu bóng."),
        ChallengeMode.ClearAll => L("Clear every bubble. Match beside ! or hit K with its color.",
            "Dọn sạch bàn. Ghép cạnh ! hoặc bắn đúng màu cạnh K.")+
            (ChallengeRun.Descending ? L(" Three misses drop the board."," Trượt 3 lần bàn hạ xuống.") : ""),
        ChallengeMode.Survival => L("Two shots without a falling bubble add 2 rows! The timer also pushes down. Avoid the red line.",
            "2 cú liền không làm rơi bóng sẽ thêm 2 hàng! Hết giờ bàn cũng hạ. Chạm vạch đỏ là thua."),
        ChallengeMode.Endless => L("Hit a marked bubble to cast its spell. Fill the quota.",
            "Bắn trúng bóng có dấu để kích phép. Phá đủ số bóng."),
        ChallengeMode.Rescue => L("Match beside, drop or cast at 3 ghosts.",
            "Ghép cạnh, làm rơi hoặc dùng phép cứu 3 ma.")+
            (ChallengeRun.Descending ? L(" Every 2 misses: drop."," Trượt 2 lần bàn hạ.") : ""),
        ChallengeMode.Precision => L("Free 6 stars from the top row. Finish in ", "Thu 6 sao ở hàng trên cùng. Thắng trong ")+ChallengeRun.Par+
            L(" shots for 3 medals. Swap to line up a match.", " lượt để nhận 3 huy chương. Đổi bóng để ghép màu."),
        _ => LevelData.mode == ModeGame.Rounded ? L("Free Boo from the rotating board.","Giải cứu Boo khỏi bàn xoay.") :
            ClassicHint()
    };

    string ClassicHint() => (LevelData.LayoutVersion == 1 ? game.currentLevel : 0) switch
    {
        3 or 4 => L("Free six stars. Swap to finish a pair.", "Thu 6 sao. Đổi bóng để ghép với một cặp cùng màu."),
        6 or 10 => L("Free six stars. Cut the links above the gaps.", "Thu 6 sao. Phá điểm nối phía trên khe hở."),
        7 or 8 => L("Free six stars. Try banking off a wall.", "Thu 6 sao. Thử bắn dội tường vào hai bên."),
        11 => L("Hard • Free six stars. Save a spell for the top.", "Khó • Thu 6 sao. Để dành phép cho hàng trên."),
        14 => L("Hard • Free six stars. Open a lane on one side.", "Khó • Thu 6 sao. Mở đường dọc một bên."),
        15 => L("Finale • Free six stars. Combine two spells.", "Màn cuối chương • Thu 6 sao. Thử ghép hai phép."),
        _ => L("Collect 6 stars.","Thu 6 ngôi sao.")
    };

    void Brief(bool opening)
    {
        if (!opening && !Freeze()) return;
        introduced=true;
        if (opening)
        {
            if (GamePlay.Instance.GameStatus != GameState.Playing) { introduced=false; return; }
            ShowIntro();
        }
        string targets = goalTitle.text+"  "+objective.text;
        var goals = game.creatorBall.Board.Stage.Goals;
        if (!ChallengeRun.Active && goals.Count > 0)
        {
            targets = "";
            foreach (var goal in goals) targets += GoalName(goal)+"  "+goal.Progress+"/"+goal.Amount+"\n";
        }
        if (!opening)
        {
            // Keep the playfield visible. Only the bottom controls are covered.
            dialog = Node(root,"Objective dock",0,181,800,362);
            dialog.anchorMin = dialog.anchorMax = new Vector2(.5f,0);
            var blocker = Node(dialog,"Block input",0,0,4096,4096).gameObject.AddComponent<Image>();
            blocker.color = Color.clear;
            pouch.gameObject.SetActive(false);
            Face("Capsule",dialog,0,65,785,223);
            string value=ChallengeRun.Active ? ModeProgress()+"  "+TacticStatus() : targets.Trim().Replace("\n"," • ");
            if(ChallengeRun.SeasonStage>0) value="Tết "+ChallengeRun.SeasonStage+" • "+value;
            Label(dialog,value+"   •   "+shots.text,0,101,27,564,Gold,35);
            Label(dialog,Mechanic(),0,46,24,573,Cream,70).textWrappingMode = TextWrappingModes.Normal;
            Face("Capsule",dialog,-162,-109,449,126);
            Label(dialog,MedalGoal(),-162,-109,24,365,Mint,61).textWrappingMode = TextWrappingModes.Normal;
            ActionButton(dialog,L("Continue","Tiếp tục"),221,-109,331,CloseMagic,true);
        }
        if (!opening) backAction=CloseMagic;
#if (DEVELOPMENT_BUILD || GB_RELEASE_PROBE)
        if (ChallengeRun.Active && opening)
        {
            var origin=cam.WorldToScreenPoint(game.boxCatapult.transform.position);
            var swap=cam.WorldToScreenPoint(game.boxSecond.transform.position);
            Debug.Log(System.FormattableString.Invariant($"GB_LAUNCH seed={LevelData.AttemptSeed} origin={origin.x:F3},{Screen.height-origin.y:F3} swap={swap.x:F3},{Screen.height-swap.y:F3}"));
        }
        Debug.Log($"GB_BRIEF mode={ChallengeRun.Mode} level={game.currentLevel} opening={opening} shots={LevelData.LimitAmount}");
#endif
    }

    void OpenMagic()
    {
        if (ChallengeRun.Active || !Freeze()) return;
        Help(true);
    }

    void Help(bool magic)
    {
        Modal(L("Help","Trợ giúp"));
        backAction = CloseMagic;
        ActionButton(dialog,L("Ghost Magic","Phép thuật"),-152,265,291,()=>Help(true),magic);
        ActionButton(dialog,L("Boosters","Trợ lực"),152,265,291,()=>Help(false),!magic);
        bool ready = game.Session.Phase == ShotPhase.Ready && !Grid.waitForAnim && !game.creatorBall.Moving &&
            !InitScript.Instance.BoostActivated && !game.Specials.Pending;
        var status = Label(dialog,ready ? "" : L("Finish the current shot first","Hãy hoàn tất lượt bắn trước"),0,-311,24,622,Gold);
        if (magic)
        {
            int id = Progress.Companion;
            bool space = game.Specials[1] == SpecialKind.None || game.Specials[0] == SpecialKind.None;
            int cost = Progress.MagicCost;
            int energy = Progress.Current.energy;
            SpellPicture(dialog,VillageArt.Special(Profile.Spell(id)),-248,135,83);
            Label(dialog,Companions[id]+" • "+Ability(id),41,135,27,471);
            Label(dialog,L("Energy  ","Năng lượng  ")+energy+L("   Cost  ","   Phí  ")+cost,0,44,29,585,Mint);
            Label(dialog,L("Earn energy on first clears. Choose a companion in the album.","Thắng màn mới để lấy năng lượng. Chọn ma trong bộ sưu tập."),0,-65,25,570,Cream,121).textWrappingMode = TextWrappingModes.Normal;
            if (ready && (!space || energy < cost)) status.text = !space ? L("Pouch full","Túi đầy") : L("Need more energy","Thiếu năng lượng");
            ActionButton(dialog,L("Confirm spell","Xác nhận phép"),0,-205,504,()=>{
                if (Progress.PrepareSpell(id)) CloseMagic();
                else status.text = L("Cannot save yet","Chưa thể lưu");
            },true).interactable = ready && space && energy >= cost;
        }
        else
        {
            string[] names = { L("Add five shots","Thêm năm lượt"),L("Color ball","Bóng màu"),L("Fire ball","Bóng lửa") };
            if (ready) status.text = L("Zero means none in inventory","Số 0 nghĩa là đã hết");
            for (int i=0;i<3;i++)
            {
                var kind = (BoostType)i;
                int count = PlayerPrefs.GetInt(kind.ToString());
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (LevelData.TestWithoutBoosts) count = 0;
#endif
                string name = names[i];
                ActionButton(dialog,name+" × "+count,0,110-i*140,527,()=>{
                    Modal(name);
                    backAction = ()=>Help(false);
                    Label(dialog,L("Use one from inventory?","Dùng một vật phẩm?"),0,120,29);
                    ActionButton(dialog,L("Confirm","Xác nhận"),0,-45,462,()=>{
                        int before = PlayerPrefs.GetInt(kind.ToString());
                        InitScript.Instance.SpendBoost(kind);
                        if (before > 0 && PlayerPrefs.GetInt(kind.ToString()) == before-1) CloseMagic();
                        else Help(false);
                    },true);
                    ActionButton(dialog,L("Cancel","Hủy"),0,-214,390,backAction);
                }).interactable = ready && count > 0;
            }
        }
        ActionButton(dialog,L("Back","Quay lại"),0,-418,321,CloseMagic);
    }

    void CloseMagic()
    {
        if (pouch) pouch.gameObject.SetActive(true);
        settings.gameObject.SetActive(false);
        ResetPanel(ref dialog);
    }

    static string GoalName(StageGoal goal) => goal.Kind switch
    {
        GoalKind.ClearBubbles => L("Clear","Phá bóng"),
        GoalKind.CollectColors => L("Color ","Màu ")+goal.Color,
        GoalKind.RescueGhosts => L("Rescue","Giải cứu"),
        GoalKind.CollectStars => L("Stars","Thu sao"),
        GoalKind.BreakObstacles => L("Obstacles","Vật cản"),
        GoalKind.ReachScore => L("Score","Điểm"),
        GoalKind.CreateSpecials => L("Specials","Đặc biệt"),
        GoalKind.ActivateCombos => "Combo",
        GoalKind.DefeatBoss => "Boss",
        _ => L("Precision","Chính xác")
    };

    TextMeshProUGUI alert;
    int lastTier=-1, lastTurn=-1;
    float clearAlert;
    void Alert(string text, bool warning=false)
    {
        if (Application.isBatchMode || dialog) return;
        if (!alert)
        {
            alert=Label(page,"",0,177,31,624,Gold);
            alert.rectTransform.anchorMin=alert.rectTransform.anchorMax=new Vector2(.5f,0);
            alert.raycastTarget=false;
        }
        alert.color=warning ? new Color(1,.5f,.26f) : Mint;
        alert.text=text;
        clearAlert=Time.time+1.25f;
        if (!Reduced) StartCoroutine(PopIn(alert.rectTransform,0));
        var audio=SoundBase.Instance;
        if (warning && audio && PlayerPrefs.GetInt("Sound",1)!=0)
            audio.GetComponent<AudioSource>().PlayOneShot(audio.hit,.55f);
    }

    TextMeshProUGUI tacticalLabel;
    int tacticalTurn=-1;
    void UpdateTactics()
    {
        var rule=ChallengeRun.Tactics;
        if (flameFill) { RefreshFlame(rule); return; }
        if (rule==null || tacticalTurn==game.Session.Sequence ||
            game.Session.Phase!=ShotPhase.Ready) return;
        tacticalTurn=game.Session.Sequence;
        if (!tacticalLabel)
        {
            // Dedicated position in the unused booster slot. No overlay on the trajectory.
            tacticalLabel=rule.Mode==ChallengeMode.Boss ?
                (SeasonSkin.Active!=null ? Label(pouch,"",329,-22,22,123,Gold,59) :
                    Label(pouch,"",293,96,23,205,Gold,61)) : Label(pouch,"",326,0,25,118,Gold,98);
            tacticalLabel.textWrappingMode=TextWrappingModes.Normal;
            tacticalLabel.raycastTarget=false;
        }
        string status=TacticStatus();
        tacticalLabel.text=status;
        bool danger=rule.Mode switch
        {
            ChallengeMode.Rescue => rule.Fuse<=2,
            ChallengeMode.Precision => ChallengeRun.NextWall!=0,
            _ => game.Session.Sequence%ChallengeRun.ShieldPeriod==ChallengeRun.ShieldPeriod-1
        };
        tacticalLabel.color=danger ? new Color(1,.57f,.28f) : Mint;
        if (danger && tacticalTurn>0 && rule.Mode!=ChallengeMode.Precision) Alert(status,true);
    }

    string TacticStatus()
    {
        var rule=ChallengeRun.Tactics;
        if (rule==null) return "";
        if (rule.Mode==ChallengeMode.Rescue) return L("Flame ","Lửa ")+rule.Fuse;
        if (rule.Mode==ChallengeMode.Boss)
        {
            int pulse=ChallengeRun.ShieldPeriod;
            return ChallengeRun.Finished ? "" : L("Counter in ","Phản đòn sau ")+(pulse-game.Session.Sequence%pulse);
        }
        return ChallengeRun.NextWall switch
        {
            -1 => L("LEFT","TRÁI"),
            1 => L("RIGHT","PHẢI"),
            _ => L("FREE","TỰ DO")
        };
    }

    LineRenderer dangerLine;
    int lastWarning = -1, displayedWave = -1;
    void PressureHud()
    {
        if (alert && clearAlert<Time.time) alert.text="";
        if (lastTurn!=game.Session.Sequence && game.Session.Phase==ShotPhase.Ready)
        {
            lastTurn=game.Session.Sequence;
            if (lastTurn>0)
            {
                if (ChallengeRun.Mode==ChallengeMode.Endless && ChallengeRun.BonusTurn==lastTurn)
                    Alert(L("3 hits! +1 shot","3 cú liên tiếp! +1 lượt"));
                else if (ChallengeRun.Mode==ChallengeMode.Endless && ChallengeRun.Descending &&
                    ChallengeRun.Pressure.misses==ChallengeRun.DropEvery-1 && ChallengeRun.DropEvery>1)
                    Alert(L("Next miss drops the board!","Trượt nữa bàn sẽ hạ!"),true);
                else if (ChallengeRun.Mode==ChallengeMode.Endless && ChallengeRun.Streak is 1 or 2)
                    Alert(L("Streak ","Liên tiếp ")+ChallengeRun.Streak+"/3");
                else if (game.Specials.LastSecond!=SpecialKind.None) Alert(L("Double spell!","Phép kết hợp!"));
                else if (game.Specials.LastEarned!=SpecialKind.None) Alert(L("Spell ready!","Đã nhận phép!"));
                else if (game.ComboCount>=2) Alert("Combo ×"+game.ComboCount);
                else if (LevelData.mode==ModeGame.Rounded && game.BankShot) Alert(L("Bank shot!","Dội tường!"));
                if(game.ComboCount>=2) AdventureFx.Accent("chain_reaction",new Vector2(0,-210));
                if(LevelData.LimitAmount==1) AdventureFx.Accent("last_shot",new Vector2(-225,-root.sizeDelta.y*.42f));
                if (LevelData.LimitAmount==1) Alert(L("Last shot!","Lượt cuối!"),true);
            }
        }
        var clock = ChallengeRun.Pressure;
        if (clock==null) return;
        if (floodText && (dry!=clock.misses || lastRows!=clock.rows))
        {
            if (dry==1 && clock.misses==0 && clock.ClearedLast)
                Alert(L("Board cleared!","Đã dọn sạch!"));
            else if (dry==1 && clock.misses==0)
                Alert(game.creatorBall.Board.Fallen==0 ? L("+2 rows!", "+2 hàng!") : L("Safe!", "Đã gỡ!"), game.creatorBall.Board.Fallen==0);
            dry=clock.misses;
            lastRows=clock.rows;
            floodText.text=dry==1 ? L("1/2 • Risk\n+2 rows","1/2 • Sắp\n+2 hàng") : L("No drop\n0 / 2","Chưa rơi\n0 / 2");
            floodText.color=dry==1 ? new Color(1,.45f,.2f) : Mint;
        }
        if (ChallengeRun.Survival || ChallengeRun.Timed)
        {
            int seconds = ChallengeRun.Timed ? clock.Seconds : clock.UntilDrop;
            bool frozen = ChallengeRun.Survival && clock.frozen>0;
            int display = frozen ? -10-(clock.frozen+GameplayPressure.Hz-1)/GameplayPressure.Hz : seconds;
            if (display != lastWarning)
            {
                if(ChallengeRun.Survival && display==2) AdventureFx.Accent("survival_danger",new Vector2(0,-200));
                lastWarning = display;
                if (frozen)
                {
                    shots.text=L("Frozen ","Đóng băng ")+(-10-display)+"s";
                    shots.color=Mint;
                }
                else
                {
                shots.text = ChallengeRun.Timed ? L("Time  ","Giờ  ")+$"{seconds/60:00}:{seconds%60:00}" : L("Drop ","Hạ ")+seconds+"s";
                shots.color = seconds<=5 ? new Color(1,.42f,.32f) : Gold;
                if (seconds is >0 and <=3 && SoundBase.Instance && PlayerPrefs.GetInt("Sound",1)!=0)
                    SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot(SoundBase.Instance.click,.65f);
                }
            }
            if (ChallengeRun.Survival)
            {
                int wave=clock.hammer ? 0 : clock.Wave;
                if (wave!=displayedWave)
                {
                    displayedWave=wave;
                    goalTitle.text=clock.hammer ? L("Hammer","Búa") : L("Wave ","Đợt ")+wave;
                }
            }
        }
        if (ChallengeRun.Mode==ChallengeMode.Boss)
        {
            goalTitle.text=ChallengeRun.Enraged ? L("RAGE HP","Máu • Cuồng") : L("Boss HP","Máu trùm");
            goalTitle.color=ChallengeRun.Enraged ? new Color(1,.45f,.23f) : Gold;
        }
        if (ChallengeRun.Mode==ChallengeMode.Boss && ChallengeRun.Enraged && lastTier<1)
        {
            lastTier=1;
            Alert(ChallengeRun.Tactics==null ? L("Rage! Shield every 2 shots","Cuồng nộ! Khiên mỗi 2 lượt") :
                L("Rage! Curse every 2 shots","Cuồng nộ! Nguyền mỗi 2 lượt"),true);
        }
        if (!ChallengeRun.Descending) return;
        if (ChallengeRun.Survival && clock.tier>lastTier)
        {
            if (lastTier>=0) Alert(L("Faster descent!","Bàn hạ nhanh hơn!"),true);
            lastTier=clock.tier;
        }
        if(SeasonSkin.Find("survival_danger_line") is Sprite stripe)
        {
            if(!seasonLine)
            {
                seasonLine=new GameObject("Danger stripe").AddComponent<SpriteRenderer>();
                seasonLine.transform.SetParent(game.transform,false);
                seasonLine.sprite=stripe;
                seasonLine.sortingOrder=300;
                seasonLine.transform.localScale=Vector3.one*(6.8f/stripe.bounds.size.x);
            }
            seasonLine.transform.position=new Vector3(0,game.creatorBall.Board.DangerY,-.4f);
            return;
        }
        if (!dangerLine)
        {
            dangerLine = new GameObject("Danger line").AddComponent<LineRenderer>();
            dangerLine.transform.SetParent(game.transform,false);
            var source=game.Balls.GetComponentInChildren<SpriteRenderer>();
            if (source) dangerLine.sharedMaterial=source.sharedMaterial;
            dangerLine.sortingOrder=300;
            dangerLine.positionCount=2;
            dangerLine.startColor=dangerLine.endColor=new Color(1,.18f,.14f,.85f);
        }
        float y=game.creatorBall.Board.DangerY;
        dangerLine.SetPosition(0,new Vector3(-3.4f,y,-.4f));
        dangerLine.SetPosition(1,new Vector3(3.4f,y,-.4f));
        dangerLine.widthMultiplier=Reduced ? .035f : .04f+.012f*Mathf.Sin(clock.tick*.25f);
    }

    void RefreshGame()
    {
        if (!score) return;
        int points = ChallengeRun.Active ? ChallengeRun.TotalScore : mainscript.Score;
        if (ChallengeRun.Needed==0 && !ChallengeRun.Timed && previousScore != points) score.text = (previousScore = points).ToString("N0");
        PressureHud();
        RefreshSigns();
        if (game.Cup!=null && tacticalTurn!=game.Session.Sequence && game.Session.Phase==ShotPhase.Ready)
        {
            tacticalTurn=game.Session.Sequence;
            if (tacticalTurn>0 && tacticalTurn<=game.Cup.Deadline) Alert(Mechanic());
        }
        UpdateTactics();
        if (!ChallengeRun.Timed && !ChallengeRun.Survival && previousShots != LevelData.LimitAmount) shots.text = L("Shots  ","Lượt  ")+(previousShots = LevelData.LimitAmount);
        var goals = game.creatorBall.Board.Stage.Goals;
        bool custom = !ChallengeRun.Active && goals.Count > 0;
        int count = ChallengeRun.Active ? ChallengeRun.Progress : custom ? goals[goalIndex].Progress : game.TargetCounter1;
        if (previousTargets != count)
        {
            previousTargets = count;
            if (custom) goalTitle.text = GoalName(goals[goalIndex]) + (goals.Count>1 ? $" {goalIndex+1}/{goals.Count}" : "");
            if (ChallengeRun.Active && !ChallengeRun.Expanded && count > 0 && previousProgress >= 0)
                ProgressPulse(count - previousProgress);
            previousProgress = count;
            objective.text = ChallengeRun.Active ? (ChallengeRun.Mode==ChallengeMode.Endless ? L("Pop ","Phá ")+Counter() : Counter()) :
                custom ? count+" / "+goals[goalIndex].Amount :
                LevelData.mode == ModeGame.Rounded ? (game.creatorBall.Board.Model.GhostFree() ? "1 / 1" : "0 / 1") :
                Mathf.Min(6,count)+" / 6";
        }
        if (hint.gameObject.activeSelf != tutorial.isActiveAndEnabled) hint.gameObject.SetActive(tutorial.isActiveAndEnabled);
        if (inventory != game.Specials.Save())
        {
            inventory = game.Specials.Save();
            for (int i=0;i<2;i++)
            {
                var kind = game.Specials[i];
                slots[i].interactable = kind != SpecialKind.None;
                slots[i].image.sprite = AdventureArt.Optional("booster") ?? VillageArt.Load(game.Specials.Selected(i) ? "button_primary_orange" : "button_secondary_purple");
                if(SeasonSkin.Find("booster"))
                {
                    SkinFace(slots[i].image,kind==SpecialKind.None?"booster_slot_empty":"booster");
                    slots[i].image.color=game.Specials.Selected(i) ? Gold : Color.white;
                }
                quantities[i].text = kind == SpecialKind.None ? "" : "1";
                icons[i].enabled = kind != SpecialKind.None;
                if (icons[i].enabled) icons[i].sprite = ThemeArt.Spell(VillageArt.Special(kind));
                var label = Caption(slots[i].transform);
                label.text = icons[i].enabled ? "" : kind == SpecialKind.None ? L("Empty","Trống") : kind.ToString();
                label.fontSizeMax = 26;
                label.rectTransform.sizeDelta = new Vector2(123,50);
            }
        }
        // Release the legacy tutorial lock before displaying the non-blocking hint.
        if (!introduced && !Application.isBatchMode && tutorial.isActiveAndEnabled &&
            GamePlay.Instance.GameStatus == GameState.PreTutorial && !game.creatorBall.Moving)
            tutorial.Stop();
        if (!introduced && !Application.isBatchMode && !tutorial.isActiveAndEnabled &&
            game.Session.Phase == ShotPhase.Ready && !game.creatorBall.Moving && !Grid.waitForAnim)
        {
            if(ChallengeRun.SeasonStage!=0) introduced=true;
            else Brief(true);
        }
        if (dialog) return;
        if (ChallengeRun.Active)
        {
            if (!ChallengeRun.Finished) return;
            // A timer-driven overflow can finish without another shot event.
            // Leave the actual crossing visible before the modal covers the board.
            if (ChallengeRun.Survival && game.creatorBall.Moving)
            {
                celebrateAfter=Mathf.Max(celebrateAfter,Time.unscaledTime+.35f);
                return;
            }
            if (Time.unscaledTime >= celebrateAfter) ModeResult(points);
            return;
        }
        bool won = win.gameObject.activeInHierarchy;
        bool rescue = offer.gameObject.activeInHierarchy;
        if (!won && !rescue && !lose.gameObject.activeInHierarchy) return;
        if (won) { Victory(); return; }
        Modal(L("Out of shots","Hết lượt bắn"),"popup_defeat");
        Picture(dialog,AdventureArt.Available?"boo_sad":"character_boo_happy",0,181,270);
        Label(dialog,L("Score  ","Điểm  ")+mainscript.Score,0,-6,43);
        if (rescue)
            ActionButton(dialog,"+"+AnimationManager.RescueShots+L(" shots • "," lượt • ")+AnimationManager.RescuePrice+L(" gems"," ngọc"),0,-137,570,()=>{
                offer.GetComponent<AnimationManager>().Play();
                ResetPanel(ref dialog);
            },true).interactable = InitScript.Gems >= AnimationManager.RescuePrice;
        ActionButton(dialog,L("Retry","Chơi lại"),0,-260,490,()=>Launch(game.currentLevel),glyph:"retry");
        ActionButton(dialog,L("Map","Bản đồ"),0,-385,396,()=>Go("map"));
    }

    void Victory()
    {
        dialog = Node(root,"Victory",0,0,792,1240);
        Dim(dialog);
        if(AdventureArt.Current!=SeasonWorld.Tet && SeasonSkin.Find("popup_victory"))
            SkinFace(Node(dialog,"Victory frame",0,0,795,1160).gameObject.AddComponent<Image>(),"popup_victory");
        int points = mainscript.Score;
        int stars = LevelData.Rating(points);
        var panel = Face("Parchment",dialog,0,-89,795,643);
        Picture(dialog,AdventureArt.Available?"boo_victory":"character_boo_happy",0,457,348);
        Face("Ribbon",dialog,0,119,668,291);
        Label(dialog,game.Cup?.Earned==true ? L("Cup won!","Đạt cúp!") : L("Victory!","Chiến thắng!"),0,150,55,386,Gold);
        for (int i=0;i<3;i++)
            ShowMedal(i,stars, i==1?290:259, i==1?162:132);
        var dark = new Color(.16f,.035f,.24f);
        Label(panel.transform,L("Score   ","Điểm   ")+points.ToString("N0"),0,game.SpareShots>0 ? 61 : 43,43,563,dark,58,false);
        if (game.SpareShots>0)
            Label(panel.transform,L("Includes spare shots  ","Gồm lượt dư  ")+game.SpareShots+" × "+GameSession.SpareValue,
                0,17,26,530,dark,34,false);
        bool orbitMode = LevelData.mode == ModeGame.Rounded;
        Picture(panel.transform,orbitMode?"character_boo_happy":"star_gold",-207,-24,60);
        var goals = game.creatorBall.Board.Stage.Goals;
        string result = goals.Count>0 ? L("Objectives   ","Mục tiêu   ")+goals.FindAll(g=>g.Completed).Count+" / "+goals.Count :
            orbitMode ? L("Boo rescued","Đã cứu Boo") : L("Collect stars   ","Thu sao   ")+Mathf.Min(6,game.TargetCounter1)+" / 6";
        Label(panel.transform,result,
            23,-24,32,396,dark,60,false);

        Celebrate();
        int coins = Mathf.Max(0,Progress.Current.coins-initialCoins);
        int gems = Mathf.Max(0,InitScript.Gems-initialGems);
        if (coins>0 || gems>0)
        {
            Face("Capsule",panel.transform,0,-92,402,77);
            Label(panel.transform,L("Rewards","Phần thưởng"),0,-90,29,315);
        }
        AdventureFx.Accent("victory",new Vector2(0,335));
        if(coins>0) AdventureFx.Accent("coin_collection",new Vector2(-126,-164));
        if(gems>0) AdventureFx.Accent("gem_collection",new Vector2(126,-164));
        if (coins>0) Reward("coin_gold",coins,gems>0?-128:0);
        if (gems>0) Reward("gem_pink",gems,coins>0?128:0);
        if (coins==0 && gems==0)
            Label(panel.transform,replayingClear && AdventureArt.Available ?
                L("Replay • No first-clear bonus","Chơi lại • Không có thưởng lần đầu") :
                L("Level complete","Đã hoàn thành"),0,-129,replayingClear?26:36,468,dark,64,false);
        void Reward(string id,int amount,int x)
        {
            Picture(panel.transform,id,x-62,-164,71);
            Label(panel.transform,"× "+amount,x+49,-164,36,140,dark,62,false);
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"VILLAGE_VICTORY level={game.currentLevel} score={points} stars={stars} coins={coins} gems={gems}");
#endif
        ActionButton(dialog,L("Continue","Tiếp tục"),0,-425,535,()=>{
            if (game.currentLevel < LevelData.CampaignLength) Launch(game.currentLevel+1);
            else Go("map");
        },true,147,glyph:"play");
        ActionButton(dialog,L("Map","Bản đồ"),-151,-553,268,()=>Go("map"));
        ActionButton(dialog,L("Retry","Chơi lại"),151,-553,268,()=>Launch(game.currentLevel),glyph:"retry");
    }
}

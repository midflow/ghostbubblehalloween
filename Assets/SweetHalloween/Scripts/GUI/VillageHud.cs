using UnityEngine;
using UnityEngine.UI;
using InitScriptName;
using GhostBubble;
using UiButton = UnityEngine.UI.Button;

public sealed partial class VillageScreen
{
    Text score, shots, objective;
    readonly UiButton[] slots = new UiButton[2];
    readonly Image[] icons = new Image[2];
    Transform win, lose, offer;
    PreTutorial tutorial;
    RectTransform hint;
    float previousShots;
    int previousScore, previousTargets, inventory;

    void InstallStage()
    {
        win = transform.Find("MenuComplete");
        lose = transform.Find("MenuGameOver");
        offer = transform.Find("MenuPreGameOver");
        tutorial = transform.Find("PreTutorial").GetComponent<PreTutorial>();
        var character = GameObject.Find("Character");
        if (character)
            foreach (var renderer in character.GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff = true;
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
        night.sprite = VillageArt.Load("Night");
        var shooter = new GameObject("Pumpkin launcher").AddComponent<SpriteRenderer>();
        shooter.sprite = VillageArt.Load("shooter_pumpkin");
        shooter.sortingLayerID = 1133925485;
        shooter.sortingOrder = -1;
        shooter.transform.position = game.boxCatapult.transform.position + Vector3.down*.59f;
        shooter.transform.localScale = Vector3.one * (1.83f / shooter.sprite.bounds.size.x);
        shooter.transform.SetParent(game.boxCatapult.transform,true);
        var boo = new GameObject("Boo").AddComponent<SpriteRenderer>();
        boo.sprite = VillageArt.Load("character_boo_happy");
        boo.sortingLayerID = shooter.sortingLayerID;
        boo.sortingOrder = -1;
        boo.transform.position = game.boxCatapult.transform.position + new Vector3(-2.35f,.28f,0);
        boo.transform.localScale = Vector3.one * (1.95f / boo.sprite.bounds.size.x);
        boo.transform.SetParent(game.boxCatapult.transform,true);
    }

    void Hud()
    {
        page.sizeDelta = Vector2.zero;
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        var top = Node(page,"Status",0,-69,800,114);
        top.anchorMin = top.anchorMax = new Vector2(.5f,1);
        Plate(top,0,0,787,115,Ink);
        Label(top,ChallengeRun.Active ? ChallengeRun.Mode+" "+ChallengeRun.Wave : L("Level ","Màn ")+game.currentLevel,-292,0,34,180,Gold);
        score = Label(top,"",-89,0,36,196);
        objective = Label(top,"",141,0,30,245,Mint);
        ActionButton(top,"II",332,0,95,()=>{
            if (GamePlay.Instance.GameStatus != GameState.Playing) return;
            settings.ShowSettings(settings.gameObject);
            Settings();
        });
        var bottom = Node(page,"Pouch",0,76,800,114);
        bottom.anchorMin = bottom.anchorMax = new Vector2(.5f,0);
        Plate(bottom,ChallengeRun.Active ? 0 : -61,0,ChallengeRun.Active ? 348 : 213,92,Ink);
        shots = Label(bottom,"",ChallengeRun.Active ? 0 : -8,0,30,174,Gold);
        if (!ChallengeRun.Active)
        {
            ActionButton(bottom,L("Magic","Phép"),128,0,116,OpenMagic);
            shots.rectTransform.anchoredPosition = new Vector2(-61,0);
            shots.rectTransform.sizeDelta = new Vector2(185,58);
        }
        for (int i=0;i<2;i++)
        {
            int slot=i;
            slots[i] = ActionButton(bottom,"+",i==0?-282:282,0,167,()=>game.ToggleSpecial(slot),false,111);
            icons[i] = Picture(slots[i].transform,i==0?"special_pumpkin_bomb":"special_witch_rocket",0,0,108);
        }
        hint = Node(page,"Aim tip",0,219,760,151);
        Plate(hint,0,0,754,149,Ink).raycastTarget = true;
        string tip = ChallengeRun.Mode switch
        {
            ChallengeMode.Boss => L("Deal 36 damage. A shield appears every third shot.","Gây 36 sát thương. Khiên xuất hiện mỗi 3 lượt."),
            ChallengeMode.Endless => L("Clear the quota to advance to the next wave.","Đạt mục tiêu để sang đợt mới."),
            ChallengeMode.Rescue => L("Break three webs to free the ghosts.","Phá ba mạng nhện để cứu ma."),
            ChallengeMode.Precision => L("Collect 6 stars in 12 shots.","Thu 6 sao trong 12 lượt."),
            _ => PreTutorial.TipFor(game.currentLevel)
        };
        Label(hint,tip,-80,0,27,554,Cream,136);
        ActionButton(hint,"OK",286,0,137,()=>tutorial.Stop(),true);
        previousScore = previousTargets = inventory = -1;
        previousShots = -1;
        RefreshGame();
    }

    void OpenMagic()
    {
        if (ChallengeRun.Active || game.Session.Phase != ShotPhase.Ready ||
            GamePlay.Instance.GameStatus != GameState.Playing || Grid.waitForAnim ||
            game.creatorBall.Moving || InitScript.Instance.BoostActivated) return;
        settings.ShowSettings(settings.gameObject);
        Modal(L("Ghost magic","Phép thuật"));
        var player = Progress.Current;
        Label(dialog,L("Energy  ","Năng lượng  ")+player.energy+L("   •   Cost  ","   •   Phí  ")+Progress.MagicCost,0,285,30);
        Label(dialog,L("First clears give energy. Tap a spell to arm it.","Thắng màn mới để nhận năng lượng. Chạm để chọn phép."),0,222,23);
        bool space = game.Specials[1] == SpecialKind.None || game.Specials[0] == SpecialKind.None;
        for (int i=0; i<Companions.Length; i++)
        {
            int index = i;
            bool unlocked = (player.albumMask & (1 << i)) != 0;
            var button = ActionButton(dialog,Companions[i]+" • "+Profile.Spell(i),i%2==0?-161:161,137-i/2*107,307,()=>{
                if (Progress.PrepareSpell(index)) CloseMagic();
                else Label(dialog,L("Cannot save yet. Try after a shot.","Chưa thể lưu. Hãy thử sau một lượt."),0,-325,22,600,Gold);
            });
            button.interactable = space && unlocked && player.energy >= Progress.MagicCost;
        }
        Label(dialog,L("Owned boosters","Trợ giúp đã có"),0,-162,26,580,Gold);
        string[] labels = {"+5",L("Color","Màu"),L("Fire","Lửa")};
        for (int i=0; i<3; i++)
        {
            var kind = (BoostType)i;
            int count = PlayerPrefs.GetInt(kind.ToString());
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (LevelData.TestWithoutBoosts) count = 0;
#endif
            ActionButton(dialog,labels[i]+" × "+count,(i-1)*210,-250,193,()=>{
                InitScript.Instance.SpendBoost(kind);
                CloseMagic();
            }).interactable = count > 0;
        }
        ActionButton(dialog,L("Back","Quay lại"),0,-405,321,CloseMagic);
    }

    void CloseMagic()
    {
        settings.gameObject.SetActive(false);
        ResetPanel(ref dialog);
    }

    void RefreshGame()
    {
        if (!score) return;
        int points = ChallengeRun.Active ? ChallengeRun.TotalScore : mainscript.Score;
        if (previousScore != points) score.text = (previousScore = points).ToString();
        if (previousShots != LevelData.LimitAmount) shots.text = L("Shots  ","Lượt  ")+(previousShots = LevelData.LimitAmount);
        int count = ChallengeRun.Active ? ChallengeRun.Progress : game.TargetCounter1;
        if (previousTargets != count)
        {
            previousTargets = count;
            objective.text = ChallengeRun.Active ? count+" / "+ChallengeRun.Target :
                LevelData.mode == ModeGame.Rounded ? L("Free Boo","Cứu Boo") :
                L("Stars  ","Sao  ")+Mathf.Min(6,count)+" / 6";
        }
        if (hint.gameObject.activeSelf != tutorial.isActiveAndEnabled) hint.gameObject.SetActive(tutorial.isActiveAndEnabled);
        if (inventory != game.Specials.Save())
        {
            inventory = game.Specials.Save();
            for (int i=0;i<2;i++)
            {
                var kind = game.Specials[i];
                slots[i].interactable = kind != SpecialKind.None;
                slots[i].targetGraphic.color = game.Specials.Selected(i) ? Gold : Plum;
                icons[i].enabled = kind is SpecialKind.Pumpkin or SpecialKind.Rocket;
                if (icons[i].enabled) icons[i].sprite = VillageArt.Load(kind==SpecialKind.Pumpkin?"special_pumpkin_bomb":"special_witch_rocket");
                slots[i].GetComponentInChildren<Text>().text = icons[i].enabled ? "" : kind==SpecialKind.None ? "+" : kind.ToString();
            }
        }
        if (dialog) return;
        if (ChallengeRun.Active)
        {
            if (!ChallengeRun.Finished) return;
            Modal(ChallengeRun.Won ? L("Victory!","Chiến thắng!") : L("Run over","Kết thúc"));
            Picture(dialog,"character_boo_happy",0,171,285);
            Label(dialog,L("Score  ","Điểm  ")+points,0,-34,40);
            ActionButton(dialog,L("Retry","Chơi lại"),0,-190,451,()=>StartMode(ChallengeRun.Mode),true);
            ActionButton(dialog,L("Home","Trang chủ"),0,-338,451,()=>Go("menu"));
            return;
        }
        bool won = win.gameObject.activeInHierarchy;
        bool rescue = offer.gameObject.activeInHierarchy;
        if (!won && !rescue && !lose.gameObject.activeInHierarchy) return;
        Modal(won ? L("Victory!","Chiến thắng!") : L("Out of shots","Hết lượt bắn"));
        Picture(dialog,"character_boo_happy",0,181,270);
        Label(dialog,L("Score  ","Điểm  ")+mainscript.Score,0,-6,43);
        if (rescue)
            ActionButton(dialog,"+"+AnimationManager.RescueShots+L(" shots • "," lượt • ")+AnimationManager.RescuePrice+L(" gems"," ngọc"),0,-137,570,()=>{
                offer.GetComponent<AnimationManager>().Play();
                ResetPanel(ref dialog);
            },true).interactable = InitScript.Gems >= AnimationManager.RescuePrice;
        else if (won && game.currentLevel < LevelData.CampaignLength)
            ActionButton(dialog,L("Next","Tiếp theo"),0,-137,490,()=>Launch(game.currentLevel+1),true);
        ActionButton(dialog,L("Retry","Chơi lại"),0,-260,490,()=>Launch(game.currentLevel));
        ActionButton(dialog,L("Map","Bản đồ"),0,-385,396,()=>Go("map"));
    }
}

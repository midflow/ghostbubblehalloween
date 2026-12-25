using TMPro;
using UnityEngine;
using InitScriptName;
using GhostBubble;
using System.Collections;

public sealed partial class VillageScreen
{
    int previousProgress = -1;
    float celebrateAfter;
    const string Boo = "character_boo_happy";

    static string ModeIcon() => ChallengeRun.Mode switch
    {
        ChallengeMode.Rescue => Boo,
        ChallengeMode.Precision => "star_gold",
        ChallengeMode.Boss => "special_pumpkin_bomb",
        _ => "bubble_blue_moon"
    };

    static string Counter()
    {
        if (ChallengeRun.Expanded) return ChallengeRun.Remaining.ToString();
        int target = ChallengeRun.Target;
        int done = Mathf.Clamp(ChallengeRun.Progress,0,target);
        return (ChallengeRun.Mode==ChallengeMode.Boss ? target-done : done)+" / "+target;
    }

    static string ModeProgress() => (ChallengeRun.Mode switch
    {
        ChallengeMode.Rescue => L("Ghosts freed","Đã cứu"),
        ChallengeMode.Precision => L("Stars collected","Sao đã thu"),
        ChallengeMode.Boss => L("Boss HP","Máu trùm"),
        ChallengeMode.Survival or ChallengeMode.TimeAttack or ChallengeMode.ClearAll => L("Remaining","Còn lại"),
        _ => L("Bubbles cleared","Bóng đã phá")
    })+"   "+Counter();

    static string MedalGoal()
    {
        if (!ChallengeRun.Active) return L("Score targets  ","Mốc điểm  ")+LevelData.star1+" / "+LevelData.star2+" / "+LevelData.star3;
        if (ChallengeRun.Survival) return L("Survived ","Sống sót ")+(ChallengeRun.Pressure.tick/20)+"s";
        if (ChallengeRun.Mode==ChallengeMode.Endless) return L("Wave ","Đợt ")+ChallengeRun.Wave;
        return L("3 medals in ","3 huy chương trong ")+ChallengeRun.Par+L(" shots"," lượt");
    }

    void FlyGhost(Vector3 point)
    {
        if (!this || !root || Reduced || Application.isBatchMode) return;
#if DEVELOPMENT_BUILD
        Debug.Log($"GB_RESCUE stage={ChallengeRun.Wave} released");
#endif
        var screen=cam.WorldToScreenPoint(point);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,
            canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,out var start)) return;
        var ghost=Picture(root,Boo,start.x,start.y,90).rectTransform;
        Vector2 end=root.InverseTransformPoint(objective.transform.position);
        celebrateAfter=Time.unscaledTime+.7f;
        StartCoroutine(Flight(ghost,start,end));
    }

    static IEnumerator Flight(RectTransform ghost,Vector2 start,Vector2 end)
    {
        float began=Time.unscaledTime;
        while (ghost)
        {
            float t=(Time.unscaledTime-began)/.68f;
            if (t>=1) break;
            float lift=Mathf.Sin(Mathf.PI*t);
            ghost.anchoredPosition=Vector2.Lerp(start,end,t*t)+new Vector2(-36,78)*lift;
            ghost.localScale=Vector3.one*(1+.48f*lift-.54f*t);
            yield return null;
        }
        if (ghost) Destroy(ghost.gameObject);
    }

    void ProgressPulse(int delta)
    {
        if (ChallengeRun.Mode==ChallengeMode.Boss)
            delta=Mathf.Min(ChallengeRun.Progress,ChallengeRun.Target)-Mathf.Min(previousProgress,ChallengeRun.Target);
        if (delta<=0 || Application.isBatchMode) return;
        bool boss=ChallengeRun.Mode==ChallengeMode.Boss;
        string text=ChallengeRun.Mode switch
        {
            ChallengeMode.Rescue => L("Freed +","Đã cứu +"),
            ChallengeMode.Precision => L("Stars +","Sao +"),
            ChallengeMode.Boss => L("Boss HP −","Máu trùm −"),
            _ => L("Cleared +","Phá +")
        };
        var chip=Face("Capsule",root,0,196,355,83);
        chip.raycastTarget=false;
        chip.rectTransform.anchorMin=chip.rectTransform.anchorMax=new Vector2(.5f,0);
        Label(chip.transform,text+delta,0,0,30,284,boss ? Gold : Mint).raycastTarget=false;
        if (!Reduced) StartCoroutine(PopIn(chip.rectTransform,0));
        Destroy(chip.gameObject,.72f);
        if (ChallengeRun.Finished) celebrateAfter=Time.unscaledTime+.78f;
    }

    static IEnumerator PopIn(RectTransform item,float delay)
    {
        float begin=Time.unscaledTime+delay;
        while (item)
        {
            float t=Mathf.Clamp01((Time.unscaledTime-begin)/.33f);
            item.localScale=Vector3.one*(1-Mathf.Pow(1-t,3)+.22f*Mathf.Sin(Mathf.PI*t));
            if (t>=1) yield break;
            yield return null;
        }
    }

    void ShowMedal(int index,int rating,int y,int size)
    {
        var medal=Picture(dialog,index<rating ? "star_gold":"star_empty",(index-1)*124,y,size);
        if (!Reduced && index<rating) StartCoroutine(PopIn(medal.rectTransform,.13f*index));
    }

    IEnumerator Sparkle(RectTransform spark,Vector2 origin,Vector2 velocity)
    {
        float began=Time.unscaledTime;
        while (spark)
        {
            float t=(Time.unscaledTime-began)/.94f;
            if (t>=1) break;
            spark.anchoredPosition=origin+velocity*t+Vector2.down*(350*t*t);
            spark.localRotation=Quaternion.Euler(0,0,t*240);
            spark.localScale=Vector3.one*Mathf.Sin(Mathf.PI*t);
            yield return null;
        }
        if (spark) Destroy(spark.gameObject);
    }

    void Celebrate()
    {
        if (Reduced || Application.isBatchMode) return;
        for (int i=0;i<12;i++)
        {
            float side=i%2==0 ? -1 : 1;
            var star=Picture(dialog,"star_gold",0,0,29+7*(i%3));
            StartCoroutine(Sparkle(star.rectTransform,new Vector2(side*103,204),
                new Vector2(side*(108+i*13),295+59*(i%5))));
        }
    }

    static void Cheer()
    {
        if (Application.isBatchMode) return;
        var sound=SoundBase.Instance;
        if (sound && sound.winSound && InitScript.sound)
            sound.GetComponent<AudioSource>().PlayOneShot(sound.winSound,.8f);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (PlayerPrefs.GetInt("Haptic",1)!=0) Handheld.Vibrate();
#endif
    }

    void ReliefOffer()
    {
        Modal(L("Continue","Tiếp tục"));
        void Back() => ModeResult(ChallengeRun.TotalScore);
        backAction=Back;
        string effect=ChallengeRun.Failure switch {
            "time"=>L("+10 seconds","+10 giây"),
            "fuse"=>L("Flame potion • Full flame","Thuốc lửa • Hồi đầy lửa"),
            _=>L("+3 shots","+3 lượt bắn")
        };
        var wallet=Progress.AidWallet;
        bool ticket=wallet.tickets>0;
        var quote=new AidQuote(wallet,Progress.ContinueCost);
        if (wallet!=Progress.Current) effect+=" • Google Play";
        Label(dialog,effect,0,240,37,540,Gold);
        Label(dialog,L("Once per run • 1 medal max • No ranking","Một lần mỗi ván • Tối đa 1 huy chương • Không xếp hạng"),0,138,27,540,Cream,91).textWrappingMode=TextWrappingModes.Normal;
        var status=Label(dialog,L("Coins ","Xu ")+wallet.coins+L("   Tickets ","   Vé ")+wallet.tickets,0,10,29,556);
        bool enough=ticket || wallet.coins>=Progress.ContinueCost;
        ActionButton(dialog,ticket ? L("Use 1 ticket","Dùng 1 vé") : enough ?
            L("Spend ","Dùng ")+Progress.ContinueCost+L(" coins"," xu") :
            L("Need ","Cần ")+Progress.ContinueCost+L(" coins"," xu"),0,-134,514,()=>{
                if (!quote.Matches(Progress.AidWallet,Progress.ContinueCost)) { ReliefOffer(); return; }
                if (!ChallengeRun.Continue(quote)) { status.text=L("Unavailable • No charge","Chưa thể tiếp tục • Chưa trừ"); return; }
                backAction=null;
                ResetPanel(ref dialog);
                shownTurn=tacticalTurn=lastTurn=-1;
                previousShots=-1;
                Alert(effect);
            },true,enabled:enough);
        System.Action<TMP_Text,System.Action> video=null;
        System.Action banner=null;
        DemoAds(ref video,ref banner);
        if (video!=null && !ticket)
            ActionButton(dialog,L("Watch video • +1 ticket","Xem video • +1 vé"),0,-249,509,()=>video(status,ReliefOffer),h:90);
        ActionButton(dialog,L("Back","Quay lại"),0,video!=null && !ticket ? -365 : -293,409,Back);
    }

    partial void PrepareResultBreak();
    static string RetryHint(string failure, ChallengeMode mode)
    {
        return failure switch
        {
            "bank" => L("Follow LEFT or RIGHT for the first bounce. FREE allows any shot.",
                "Dội tường đầu tiên theo TRÁI hoặc PHẢI. TỰ DO cho phép mọi hướng."),
            "line" when mode==ChallengeMode.Survival => L("Drop loose groups. Two shots without a drop push the board down.",
                "Cắt cụm cho bóng rơi. Hai cú không làm rơi bóng sẽ ép bàn xuống."),
            "line" => L("Clear the lowest bubbles before they cross the danger line.",
                "Dọn bóng thấp nhất trước khi chúng chạm vạch đỏ."),
            "time" => L("Cut support bubbles to drop several groups in one shot.",
                "Bắn đứt điểm nối để làm rơi nhiều cụm trong một lượt."),
            "fuse" => L("Rescue a ghost before the flame runs out to refill it.",
                "Cứu một ma trước khi lửa tắt để hồi đầy."),
            _ => null
        };
    }

    void ModeResult(int points)
    {
        bool won=ChallengeRun.Won;
        int wave=ChallengeRun.Wave;
        var mode=ChallengeRun.Mode;
        bool endless=mode is ChallengeMode.Endless or ChallengeMode.Survival;
        int seasonal=ChallengeRun.SeasonStage;
        bool next=won && !ChallengeRun.RecordFailed && (seasonal>0 ?
            seasonal<TetEvent.Count && TetEvent.Accessible : wave<ChallengeRun.Unlocked(mode));
#if GB_QA05
        if(seasonal>0 && ChallengeRun.PreviewStage) next=false;
#endif
        string title=won ? mode switch
        {
            ChallengeMode.Rescue => L("All ghosts safe!","Đã cứu đủ ma!"),
            ChallengeMode.Precision => L("Six stars!","Đủ 6 sao!"),
            ChallengeMode.ClearAll or ChallengeMode.TimeAttack => L("Board clear!","Đã dọn sạch!"),
            _ => L("Boss defeated!","Hạ trùm!")
        } : ChallengeRun.Failure switch
        {
            "bank" => L("Wrong wall","Sai hướng dội"),
            "fuse" => L("Flame out","Tắt lửa"),
            "time" => L("Time’s up!","Hết giờ!"),
            "line" => L("Line crossed","Chạm vạch đỏ"),
            _ => L("Out of shots","Hết lượt bắn")
        };
        Modal(title,won?"popup_victory":"popup_defeat");
        PrepareResultBreak();
        if (won)
        {
            Cheer();
            Celebrate();
            int count=mode==ChallengeMode.Rescue ? 3 : 1;
            for (int i=0;i<count;i++)
            {
                int offset=i-count/2;
                var hero=Picture(dialog,mode==ChallengeMode.Precision ? "score_cup_pumpkin":mode==ChallengeMode.Boss ? "special_pumpkin_bomb" : Boo,
                    offset*154,264-31*Mathf.Abs(offset),offset==0 ? 190:137);
                if (!Reduced) StartCoroutine(PopIn(hero.rectTransform,.12f*i));
            }
            for (int i=0;i<3;i++) ShowMedal(i,ChallengeRun.Rating,i==1?121:104,99);
        }
        else
        {
            Picture(dialog,ModeIcon(),0,253,154);
            string hint=RetryHint(ChallengeRun.Failure,mode);
            if (hint!=null)
                Label(dialog,hint,0,120,26,544,Gold,81).textWrappingMode=TextWrappingModes.Normal;
            else Label(dialog,endless ? L("Wave ","Đợt ")+wave : MedalGoal(),0,125,32,546,Gold);
        }
        Label(dialog,ModeProgress()+(mode==ChallengeMode.Boss ? "  "+TacticStatus() : "")+(ChallengeRun.Needed>0 ? L(" • Pumpkins "," • Bí ngô ")+ChallengeRun.Lanterns+"/"+ChallengeRun.Needed : ""),0,31,38,572,Mint);
        Label(dialog,L("Score ","Điểm ")+points.ToString("N0")+"   •   "+L("Shots used ","Đã bắn ")+game.Session.Sequence,0,-39,30,580);
        string record=seasonal>0 ? "Tết  "+seasonal+"/18   •   "+L("Best ","Kỷ lục ")+TetEvent.Record.stars[seasonal-1]+"/3" :
            ChallengeRun.Survival ? L("Best  ","Kỷ lục  ")+Progress.Current.survivalScore : endless ? L("Best  ","Kỷ lục  ")+Progress.Current.endlessScore :
            L("Best medals  ","Kỷ lục huy chương  ")+Progress.Current.modeStars[Profile.Slot(mode,wave)]+"/3";
        if (ChallengeRun.Award>0) record+="   +"+ChallengeRun.Award+L(" coins"," xu");
#if GB_QA05
        if(ChallengeRun.PreviewStage) record=L("QA preview • No rewards","Chơi thử QA • Không cấp thưởng");
#endif
        Label(dialog,ChallengeRun.RecordFailed ? L("Record not saved","Chưa lưu kỷ lục") : record,0,-106,28,578,Gold);
        void Retry()
        {
            if (loading) return;
            if(seasonal>0) { PlayTet(seasonal); return; }
            // Reuse only a settled Rescue board. New stages, victories and
            // other rulesets retain their normal scene initialization.
            if (mode==ChallengeMode.Rescue && !won && ChallengeRun.Finished &&
                ChallengeRun.Mode==mode && ChallengeRun.StageId==wave &&
                GamePlay.Instance.GameStatus==GameState.WaitForPopup &&
                game.Session.Phase is ShotPhase.Ready or ShotPhase.Lose && CanReuseGrid())
            {
                StartCoroutine(RestartBoard());
                return;
            }
            StartMode(mode,endless ? 1 : wave);
        }
        if (next) ActionButton(dialog,L("Next","Tiếp theo")+"  "+((seasonal>0?seasonal:wave)+1),0,-217,507,()=>{
            if(seasonal>0) PlayTet(seasonal+1);
            else StartMode(mode,wave+1);
        },true);
        else ActionButton(dialog,L("Retry","Chơi lại"),0,-217,507,Retry,true,glyph:"retry");
        bool aid=ChallengeRun.CanContinue;
        ActionButton(dialog,L("Home","Trang chủ"),next || aid ? -142 : 0,-353,next || aid ? 266 : 424,()=>{ ResultBreak(); Go("menu"); },glyph:"home");
        if (aid) ActionButton(dialog,L("Continue","Tiếp tục"),142,-353,266,ReliefOffer);
        if (ChallengeRun.Assisted) Label(dialog,L("Assisted • Local only","Có trợ giúp • Không xếp hạng"),0,348,23,540,Gold);
        if (next) ActionButton(dialog,L("Retry","Chơi lại"),142,-353,266,Retry,glyph:"retry");
#if DEVELOPMENT_BUILD
        Debug.Log($"GB_RESULT mode={mode} stage={wave} won={won} progress={ChallengeRun.Progress} target={ChallengeRun.Target} rating={ChallengeRun.Rating} award={ChallengeRun.Award} next={next} saved={!ChallengeRun.RecordFailed}");
#endif
    }
}

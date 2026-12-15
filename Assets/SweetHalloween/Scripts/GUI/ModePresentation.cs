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
        ChallengeMode.Boss => "special_thunder_spell",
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

    void ModeOpening()
    {
        bool wave = ChallengeRun.Mode==ChallengeMode.Endless && ChallengeRun.Wave>1;
        if (wave)
        {
            Label(dialog,L("Wave cleared!  ","Đã vượt đợt ")+(ChallengeRun.Wave-1)+"  •  "+
                ChallengeRun.PreviousCleared+" / "+ChallengeRun.PreviousTarget,0,283,34,550,Gold);
            var trophy=Picture(dialog,"score_cup_pumpkin",0,190,125);
            if (!Reduced) StartCoroutine(PopIn(trophy.rectTransform,0));
            Label(dialog,ChallengeRun.RecordFailed ? L("Record not saved","Chưa lưu kỷ lục") :
                L("Total score  ","Tổng điểm  ")+ChallengeRun.TotalScore,0,101,30,554,Mint);
            Cheer();
#if DEVELOPMENT_BUILD
            Debug.Log($"GB_WAVE_CLEAR wave={ChallengeRun.Wave-1} count={ChallengeRun.PreviousCleared} target={ChallengeRun.PreviousTarget} score={ChallengeRun.TotalScore}");
#endif
        }
        else
        {
            Picture(dialog,ModeIcon(),0,213,172);
            Label(dialog,MedalGoal(),0,93,31,570,Mint);
        }
        if (ChallengeRun.Tactics!=null)
            Label(dialog,TacticStatus()+"   •   "+L("Route ","Nhánh ")+(ChallengeRun.Tactics.Variant+1),0,312,31,533,Gold);
        Label(dialog,ModeProgress()+"   •   "+shots.text,0,18,32,581,Gold);
        Label(dialog,Mechanic(),0,-117,31,570,Cream,192).textWrappingMode=TextWrappingModes.Normal;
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

    void ModeResult(int points)
    {
        bool won=ChallengeRun.Won;
        int wave=ChallengeRun.Wave;
        var mode=ChallengeRun.Mode;
        bool endless=mode is ChallengeMode.Endless or ChallengeMode.Survival;
        bool next=won && !ChallengeRun.RecordFailed && wave<ChallengeRun.Unlocked(mode);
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
        Modal(title);
        if (won)
        {
            Cheer();
            Celebrate();
            int count=mode==ChallengeMode.Rescue ? 3 : 1;
            for (int i=0;i<count;i++)
            {
                int offset=i-count/2;
                var hero=Picture(dialog,mode==ChallengeMode.Precision ? "score_cup_pumpkin":Boo,
                    offset*154,264-31*Mathf.Abs(offset),offset==0 ? 190:137);
                if (!Reduced) StartCoroutine(PopIn(hero.rectTransform,.12f*i));
            }
            for (int i=0;i<3;i++) ShowMedal(i,ChallengeRun.Rating,i==1?121:104,99);
        }
        else
        {
            Picture(dialog,ModeIcon(),0,253,154);
            Label(dialog,endless ? L("Wave ","Đợt ")+wave : MedalGoal(),0,125,32,546,Gold);
        }
        Label(dialog,ModeProgress()+(mode==ChallengeMode.Boss ? "  "+TacticStatus() : ""),0,31,38,572,Mint);
        Label(dialog,L("Score ","Điểm ")+points.ToString("N0")+"   •   "+L("Shots used ","Đã bắn ")+game.Session.Sequence,0,-39,30,580);
        string record=ChallengeRun.Survival ? L("Best  ","Kỷ lục  ")+Progress.Current.survivalScore : endless ? L("Best  ","Kỷ lục  ")+Progress.Current.endlessScore :
            L("Best medals  ","Kỷ lục huy chương  ")+Progress.Current.modeStars[Profile.Slot(mode,wave)]+"/3";
        if (ChallengeRun.Award>0) record+="   +"+ChallengeRun.Award+L(" coins"," xu");
        Label(dialog,ChallengeRun.RecordFailed ? L("Record not saved","Chưa lưu kỷ lục") : record,0,-106,28,578,Gold);
        void Retry() => StartMode(mode,endless ? 1 : wave);
        if (next) ActionButton(dialog,L("Next","Tiếp theo")+"  "+(wave+1),0,-217,507,()=>StartMode(mode,wave+1),true);
        else ActionButton(dialog,L("Retry","Chơi lại"),0,-217,507,Retry,true,glyph:"retry");
        ActionButton(dialog,L("Home","Trang chủ"),next ? -142 : 0,-353,next ? 266 : 424,()=>Go("menu"),glyph:"home");
        if (next) ActionButton(dialog,L("Retry","Chơi lại"),142,-353,266,Retry,glyph:"retry");
#if DEVELOPMENT_BUILD
        Debug.Log($"GB_RESULT mode={mode} stage={wave} won={won} progress={ChallengeRun.Progress} target={ChallengeRun.Target} rating={ChallengeRun.Rating} award={ChallengeRun.Award} next={next} saved={!ChallengeRun.RecordFailed}");
#endif
    }
}

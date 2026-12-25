using System.Collections;
using GhostBubble;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class VillageScreen
{
    static int pendingSeal;
    const int Muzzle=-325;
    SealSession seal;
    SealAim sealAim;
    string sealOwner;
    Image guardian;
    RectTransform field,links,overlay;
    readonly RectTransform[] trail=new RectTransform[28];
    bool dragging,flying,practice;
    int fingerFrame;
    static readonly string[] Orbs={"","bubble_blue_moon","bubble_green_leaf","bubble_red_heart","bubble_purple_star","bubble_yellow_sun"};
    static bool SealPreview(int id)
    {
#if GB_QA05
        return TetEvent.Preview && TetEvent.Puzzle(id)!=null;
#else
        return false;
#endif
    }

    void OpenSeal(SealPuzzle puzzle)
    {
        practice=puzzle.Stage>TetEvent.Record.Open;
        if(!TetEvent.Accessible || (practice && !SealPreview(puzzle.Stage)) || !AdventureArt.EnterEvent())
        {
            TetHub();
            return;
        }
        district=(puzzle.Stage-1)/6;
        sealOwner=Progress.Current.owner;
        var saved=TetEvent.ResumeSeal(puzzle,TetEvent.Record.SavedSeal(puzzle.Stage));
        seal=saved ?? new SealSession(puzzle);
        sealAim=new SealAim();
#if GB_QA05
        Debug.Log($"G09_OPEN {puzzle.Stage} rev={seal.Board.Revision} restored={saved!=null} practice={practice}");
#endif
        HideBanner();
        ResetPanel(ref page);
        ResetPanel(ref dialog);
        dialog=Node(root,"Seal chamber",0,0,800,1280);
        var art=Picture(dialog,"gameplay_pumpkin_village",0,0,800);
        if(art.sprite)
        {
            float ratio=art.sprite.rect.width/art.sprite.rect.height;
            float height=Mathf.Max(root.rect.height+400,900/ratio);
            art.rectTransform.sizeDelta=new Vector2(ratio*height,height);
        }
        Dim(dialog).color=new Color(.065f,.016f,.14f,.39f);
        field=Node(dialog,"Playfield",0,0,800,1280);
        field.localScale=Vector3.one*Mathf.Min(1,root.rect.height/1280f);
        Face("Capsule",field,0,530,515,107);
        guardian=puzzle.Boss ? FestivalLayer(field,Guardian+"idle",-188,538,137,137) : null;
        ActionButton(field,"?",-315,530,96,SealHelp,h:96,skin:"Round");
        ActionButton(field,"II",315,530,96,SealPause,h:96,skin:"Round",glyph:"pause");
        var rail=Picture(field,"anchor_rail",0,402,640);
        rail.rectTransform.sizeDelta=new Vector2(665,48);
        for(int side=-1;side<=1;side+=2)
        {
            var stone=Picture(field,"bubble_purple_star",SealPuzzle.PostX(side),Muzzle+SealPuzzle.PostY,68);
            stone.sprite=SeasonSkin.Find("obstacle.stone") ?? stone.sprite;
            Label(field,side<0?"‹":"›",side*379,72,60,40,Gold);
        }
        Picture(field,"shooter_pumpkin",0,Muzzle-48,130);
        for(int i=0;i<trail.Length;i++)
            trail[i]=Label(field,"•",0,0,30,25,Mint).rectTransform;
        RefreshSeal();
    }

    void LeaveSeal()
    {
        sealAim.Dispose();
        sealAim=null;
        seal=null;
        AdventureArt.ReturnHome();
        Build();
        TetMap();
    }

    void SealOverlay(string title)
    {
        dragging=false;
        ResetPanel(ref overlay);
        overlay=Node(field,"Instructions",0,0,800,1200);
        Dim(overlay);
        Label(overlay,title,0,375,47,722,Gold);
        backAction=ResumeSeal;
    }
    void ResumeSeal()
    {
        ResetPanel(ref overlay);
        fingerFrame=Time.frameCount;
        backAction=SealPause;
    }
    void SealHelp()
    {
        if(flying || overlay) return;
        SealOverlay(L("Break the seals","Phá phong ấn"));
        string[] tips={
            L("Match the lowest orb of any bright chain.","Bắn cùng màu vào bóng dưới cùng của dây sáng."),
            L("Clear the lowest tier number first.","Phá hết tầng số nhỏ trước để mở tầng tiếp."),
            L("Drag to aim. Bank around rocks. Release to fire.","Kéo ngắm, bật tường né đá. Thả để bắn."),
            L("Drag down to cancel. Swap keeps your current orb.","Kéo xuống để hủy. Đổi để giữ bóng hiện tại."),
            L("+B / +R give a bomb / rocket. Tap to arm.","+B / +R tặng bom / tên lửa. Bấm để nạp."),
            L("B needs a bomb. X needs both on one shot.","B cần bom. X cần cả hai phép cùng một cú."),
            L("One shot per link. Free retry, no paid items.","Mỗi mắt một lượt. Chơi lại miễn phí, không tốn đồ."),
            seal.Board.RageAt>0?L("At half HP each miss burns a swap.","Nửa máu, mỗi cú trượt mất thêm một lần đổi."):""
        };
        for(int i=0;i<tips.Length;i++) Label(overlay,tips[i],0,267-i*64,30,724,i==5?Gold:Cream);
        ActionButton(overlay,L("Play","Chơi"),0,-308,350,ResumeSeal,true);
        ActionButton(overlay,L("Map","Bản đồ"),0,-438,350,LeaveSeal);
    }
    void SealPause()
    {
        if(flying || overlay) return;
        SealOverlay(L("Seal chamber","Điện phong ấn")+"  "+seal.Board.Stage);
        ActionButton(overlay,L("Resume","Tiếp tục"),0,180,432,ResumeSeal,true);
        ActionButton(overlay,L("Restart","Chơi lại"),0,45,432,RestartSeal);
        ActionButton(overlay,L("Map","Bản đồ"),0,-90,432,LeaveSeal);
        ActionButton(overlay,L("How to play","Cách chơi"),0,-225,432,()=>{ ResumeSeal(); SealHelp(); });
        Label(overlay,
#if GB_QA05
            practice?L("QA practice • no rewards or save","QA tập thử • không thưởng, không lưu"):
#endif
            L("Your moves are saved after each shot.","Các nước đi được lưu sau mỗi cú."),0,-367,26,702,Mint);
    }
    void RestartSeal()
    {
        var previous=seal;
        seal=new SealSession(seal.Board);
        if(!KeepSeal()) {seal=previous; SaveError();return;}
#if GB_QA05
        Debug.Log($"G09_RETRY {seal.Board.Stage} turn={seal.State.Turn}");
#endif
        ResumeSeal();
        RefreshSeal();
    }
    void SaveError()
    {
        SealOverlay(L("Could not save","Không thể lưu"));
        Label(overlay,L("Return to the last saved move.","Trở về nước đi đã lưu gần nhất."),0,120,32,700);
        backAction=LeaveSeal;
        ActionButton(overlay,L("Map","Bản đồ"),0,-120,422,LeaveSeal);
    }
    bool KeepSeal() => practice || Progress.CommitSeal(seal,sealOwner);
    void ChooseSeal(bool swap,int cast)
    {
        if(flying || overlay) return;
        seal.Select(swap,cast);
        if(!KeepSeal()) {SaveError();return;}
        RefreshSeal();
    }

    void RefreshSeal()
    {
        ResetPanel(ref links);
        links=Node(field,"Anchors",0,0,800,1280);
        ResumeSeal();
        dragging=false;
        foreach(var dot in trail) dot.gameObject.SetActive(false);
        var b=seal.Board;
        var s=seal.State;
        sealAim.Set(s);
        int phase=b.Phase(s);
        bool rage=b.Enraged(s);
        if(guardian) guardian.sprite=FestivalSprite(Guardian+(s.Count==0?"defeated":rage || phase>1?"angry":"idle"));
        int dx=b.Boss?57:0;
        string title=(b.Boss?L("Boss ","Trùm "):L("Seal ","Ấn "))+b.Stage;
#if GB_QA05
        if(practice) title="QA "+title;
#endif
        Label(links,title+"   •   "+(b.Boss?L("HP ","Máu "):L("Left ","Còn "))+s.Count+"/"+b.Total,dx,549,33,b.Boss?334:443,Gold);
        string step=b.Boss ? (phase==1?L("Armor","Giáp"):phase==2 && b.Phases==3?L("Seal","Ấn"):L("Core","Lõi")) : L("Tier","Tầng");
        Label(links,step+" "+phase+"/"+b.Phases+(rage?L(" • ENRAGED"," • CUỒNG NỘ"):""),dx,508,26,b.Boss?334:453,rage?Gold:Mint);
        for(int k=0;k<b.Total;k++)
            Label(links,"●",(k-(b.Total-1)*.5f)*25,458,21,30,k<s.Count?(rage?new Color(1,.37f,.24f):Mint):Color.gray);
        for(int i=0;i<4;i++)
        for(int j=1;j<=s.Left(i);j++)
        {
            int x=SealPuzzle.X(i),y=Muzzle+SealPuzzle.Y(j);
            bool live=j==s.Left(i) && b.Ready(s,i);
            var orb=Picture(links,Orbs[b.Link(i,j)-'0'],x,y,72);
            if(!live) orb.color=new Color(.72f,.7f,.83f,.84f);
            Label(links,b.Link(i,j,1).ToString(),x-38,y,23,28,live?Gold:Cream);
            char rune=b.Link(i,j,2);
            if(rune!='.') Label(links,rune=='+'?"+B":rune=='*'?"+R":rune.ToString(),x+48,y,24,47,rune=='+'||rune=='*'?Mint:Gold);
        }
        if(b.End(s)) {SealResult();return;}
        char next=b.Ammo[s.Turn+1];
        Picture(links,Orbs[(seal.Swap?next:s.Current)-'0'],0,Muzzle,50);
        Picture(links,Orbs[(seal.Swap?s.Current:next)-'0'],-155,Muzzle,63);
        ActionButton(links,L("Swap ","Đổi ")+s.Trades,-269,Muzzle,156,()=>ChooseSeal(!seal.Swap,seal.Cast),
                     seal.Swap,h:88,enabled:b.CanSwap(s));
        for(int bit=1;bit<=2;bit++)
        {
            int option=bit;
            int x=bit==1?174:296;
            var btn=ActionButton(links,bit==1?"B":"R",x,Muzzle,102,()=>ChooseSeal(seal.Swap,seal.Cast^option),
                (seal.Cast&bit)!=0,h:92,enabled:(s.Magic&bit)!=0);
            var icon=SpellPicture(btn.transform,bit==1?"special_pumpkin_bomb":"special_witch_rocket",0,51,58);
            if((s.Magic&bit)==0) icon.color=Color.gray;
        }
        Label(links,L("Shots ","Lượt ")+(b.Budget-s.Turn)+"   •   "+(seal.Cast==3?"COMBO":seal.Cast==1?"+ B":seal.Cast==2?"+ R":L("Up next","Đạn kế tiếp")),0,-463,30,700,Gold);
        int count=b.Budget-s.Turn-1;
        for(int k=0;k<count;k++) Picture(links,Orbs[b.Ammo[s.Turn+2+k]-'0'],(k-(count-1)*.5f)*45,-525,44);
    }

    void SealResult()
    {
        bool win=seal.State.Count==0;
        SealOverlay(win?L("Seals broken!","Đã phá phong ấn!"):L("Out of shots","Hết lượt"));
        backAction=LeaveSeal;
        if(win && !Reduced) FestivalLayer(overlay,"fx_firework",0,205,520,300);
        FestivalLayer(overlay,win && seal.Board.Boss?Guardian+"defeated":win?"boo_cheer":"boo_sad",0,202,199,199);
        string result=win?(practice?L("Practice clear • no rewards","Hoàn thành tập thử • không thưởng"):L("3 medals earned","Nhận 3 huy chương")):
            L("Links remaining • ","Mắt xích còn lại • ")+seal.State.Count;
        Label(overlay,result,0,46,32,714,Gold);
        int next=seal.Board.Stage+1;
        if(win && next<=TetEvent.Count && next<=TetEvent.Record.Open)
            ActionButton(overlay,L("Next ","Tiếp ")+next,0,-88,421,()=>{ LeaveSeal();PlayTet(next); },true);
        ActionButton(overlay,L("Retry","Chơi lại"),0,-221,421,RestartSeal,!win);
        ActionButton(overlay,L("Map","Bản đồ"),0,-356,421,LeaveSeal);
    }

    void SealTick()
    {
        if(flying || overlay || Time.frameCount==fingerFrame) return;
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(field,Input.mousePosition,
            canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var point)) return;
        point.y-=Muzzle;
        if(Input.GetMouseButtonDown(0) && point.y>102 && point.y<760 && Mathf.Abs(point.x)<400)
            dragging=true;
        if(!dragging) return;
        if(point.y<70 || Input.touchCount>1 || (!Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0)))
        {
            dragging=false;
            foreach(var dot in trail) dot.gameObject.SetActive(false);
            return;
        }
        var path=sealAim.Trace(Mathf.Atan2(point.x,point.y)*Mathf.Rad2Deg);
        for(int k=0;k<trail.Length;k++)
        {
            trail[k].gameObject.SetActive(true);
            trail[k].anchoredPosition=path.At((k+1f)/trail.Length)+Vector2.up*Muzzle;
        }
        if(Input.GetMouseButtonUp(0)) StartCoroutine(FireSeal(path));
    }

    IEnumerator FireSeal(SealAim.Path path)
    {
        flying=true;
        dragging=false;
        foreach(var dot in trail) dot.gameObject.SetActive(false);
        var s=seal.State;
        var b=seal.Board;
        var ball=Picture(field,Orbs[(seal.Swap?b.Ammo[s.Turn+1]:s.Current)-'0'],0,Muzzle,50);
        string effect=seal.Cast==3?"COMBO":seal.Cast==1?"B":seal.Cast==2?"R":"";
        float duration=Reduced?.11f:path.Length/1550f;
        // Commit once before flight. A background kill cannot replay a paid-out hit.
        seal.Shoot(path.Hit);
        bool saved=KeepSeal();
#if GB_QA05
        Debug.Log($"G09_SHOT {b.Stage} turn={seal.State.Turn} remaining={seal.State.Count} end={b.End(seal.State)}");
#endif
        for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
        {
            ball.rectTransform.anchoredPosition=Vector2.up*Muzzle+path.At(t/duration);
            yield return null;
        }
        Destroy(ball.gameObject);
        if(!Reduced && seal.State.Count<s.Count)
        {
            if(guardian) guardian.sprite=FestivalSprite(Guardian+(seal.State.Count==0?"defeated":"hit"));
            FestivalLayer(links,effect==""?"fx_petal":"fx_spark",path.Stop.x,Muzzle+path.Stop.y,134,134);
            if(effect!="") FestivalLayer(links,"boo_cast",-266,-174,129,129);
            var pop=Label(links,effect!=""?effect:"−1",
                path.Stop.x,Muzzle+path.Stop.y,36,166,Gold);
            for(float t=0;t<.18f;t+=Time.unscaledDeltaTime)
            {
                pop.rectTransform.localScale=Vector3.one*(1+t*2);
                yield return null;
            }
        }
        flying=false;
        if(!saved) SaveError();
        else RefreshSeal();
    }
}

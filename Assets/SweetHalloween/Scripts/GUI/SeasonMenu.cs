using GhostBubble;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class VillageScreen
{
    int district;
    static Sprite FestivalSprite(string key) =>
        Resources.Load<Sprite>("Seasons/"+SeasonWorld.Tet+"/"+key);

    // Optional map, portrait and FX layers belong to their view, never the static skin cache.
    static Image FestivalLayer(Transform parent,string key,float x,float y,float w,float h)
    {
        var image=Node(parent,key,x,y,w,h).gameObject.AddComponent<Image>();
        image.raycastTarget=false;
        image.sprite=FestivalSprite(key);
        image.enabled=image.sprite!=null;
        image.preserveAspect=true;
        return image;
    }

    void FestivalBackdrop(string key)
    {
        ResetPanel(ref dialog);
        HideBanner();
        dialog=Node(root,"Festival",0,0,800,1280);
        float height=Mathf.Max(root.rect.height,root.rect.width*2400f/1080)+40;
        FestivalLayer(dialog,key,0,0,height*1080/2400,height);
        Dim(dialog).color=new Color(.05f,.01f,.06f,.26f);
    }
    void CloseDistrict()
    {
        Build();
        Resources.UnloadUnusedAssets();
    }
    string Guardian => "boss_"+(district==0?"garden":district==1?"gate":"goat")+"_";

    string FestivalStatus() =>
#if GB_QA05
        TetEvent.Preview ? L("QA preview • Tết 2027","Bản thử QA • Tết 2027") :
#endif
        TetEvent.World.Live(TetEvent.Now) ? L("Free • Days left  ","Miễn phí • Còn ")+TetEvent.World.DaysLeft(TetEvent.Now)+L(""," ngày") :
        TetEvent.Library.Owns(SeasonWorld.Spring) ? L("Owned • Play anytime","Đã sở hữu • Chơi mọi lúc") :
        L("Free Jan 23 – Feb 19, 2027 • UTC+7","Miễn phí 23/1 – 19/2/2027 • UTC+7");

    void FestivalPortrait(float y)
    {
        var image=Picture(dialog,"character_boo_happy",0,y,236);
        image.sprite=SeasonSkin.Thumbnail(SeasonWorld.Tet) ?? image.sprite;
        image.preserveAspect=true;
    }

    void TetInvitation()
    {
        Modal(L("Spring festival","Hội xuân"));
        FestivalLayer(dialog,"invitation",0,217,540,245);
        FestivalLayer(dialog,"boo_wave",0,217,223,223);
        Label(dialog,FestivalStatus(),0,54,31,560,Gold);
        Label(dialog,L("Use the Tết theme everywhere?","Dùng chủ đề Tết cho cả game?"),0,-13,31,570);
        void Choose(bool apply)
        {
            TetEvent.Record.invited=true;
            if(!Progress.SaveSettings()) TetEvent.Record.invited=false;
            if(apply) StartCoroutine(ApplyTheme(SeasonWorld.Tet));
            else Build();
        }
        backAction=()=>Choose(false);
        ActionButton(dialog,L("Use Tết theme","Dùng chủ đề Tết"),0,-147,532,()=>Choose(true),true);
        ActionButton(dialog,L("Keep my theme","Giữ giao diện cũ"),0,-274,532,backAction);
        Label(dialog,L("Change anytime in Themes","Đổi bất cứ lúc nào trong Chủ đề"),0,-397,26,572,Mint);
    }

    void TetHub()
    {
        district=(TetEvent.Record.Open-1)/6;
        TetMap();
    }

    string DistrictName() => district switch {
        0=>L("Apricot blossom market","Chợ hoa mai"),
        1=>L("Lantern wharf","Bến đèn lồng"),
        _=>L("Midnight courtyard","Sân đình giao thừa")
    };

    partial void SeasonShop(ref System.Action open);

    void TetMap()
    {
        Modal("Tết 2027");
        backAction=Build;
        var record=TetEvent.Record;
        System.Action shop=null;
        SeasonShop(ref shop);
        if(!TetEvent.Accessible)
        {
            FestivalLayer(dialog,"world_card",0,195,520,293);
            Label(dialog,FestivalStatus(),0,11,31,580,Gold);
            if(shop!=null)
                ActionButton(dialog,L("Play • Buy or restore","Play • Mua hoặc khôi phục"),0,-113,551,shop,h:96);
            else Label(dialog,L("Progress kept • Permanent access unavailable","Giữ tiến trình • Chưa mở bán vĩnh viễn"),0,-84,26,586);
            ActionButton(dialog,L("Back","Quay lại"),0,-271,385,Build);
            return;
        }
        FestivalBackdrop(district==0?"map_market":district==1?"map_lanterns":"map_midnight");
        backAction=CloseDistrict;
        Face("Capsule",dialog,0,514,605,88);
        FestivalLayer(dialog,TetEvent.Library.Owns(SeasonWorld.Spring)?"owned":"limited",-248,514,55,55);
        Label(dialog,FestivalStatus()+"   •   "+record.Total+"/54",26,514,28,484,Gold);
        Face("Capsule",dialog,0,403,480,92);
        Label(dialog,DistrictName(),0,403,36,398);
        ActionButton(dialog,"‹",-302,403,102,()=>{ district--; TetMap(); },h:100,skin:"Round",glyph:"arrow_left",enabled:district>0);
        ActionButton(dialog,"›",302,403,102,()=>{ district++; TetMap(); },h:100,skin:"Round",glyph:"arrow_right",enabled:district<2);
        FestivalLayer(dialog,Guardian+"idle",0,252,190,190);
        for(int j=0;j<6;j++)
        {
            int stage=district*6+j+1;
            bool open=stage<=record.Open || SealPreview(stage) || TetEvent.RescuePreview(stage);
            int best=record.stars[stage-1];
            string caption=(stage%6==0 ? L("Boss ","Trùm ") : TetEvent.Puzzle(stage)!=null ? L("Seal ","Ấn ") : "")+stage;
#if GB_QA05
            if(stage>record.Open && open) caption="QA "+stage;
#endif
            var b=ActionButton(dialog,open ? caption : "",(j%3-1)*226,91-j/3*152,207,
                ()=>PlayTet(stage),stage==record.Open,h:108,enabled:open);
            if(!open) FestivalLayer(b.transform,"map_lock",0,0,74,74);
            else
            {
                if(best>0) Label(b.transform,"★ "+best+"/3",0,-57,25,155,Gold);
                if(stage==record.Open) FestivalLayer(b.transform,"map_node",-79,35,36,36);
            }
        }
        ActionButton(dialog,L("Quests & treasures","Nhiệm vụ và báu vật"),0,-218,542,TetJournal,h:95);
        if(AdventureArt.Current!=SeasonWorld.Tet)
            ActionButton(dialog,L("Apply Tết theme","Dùng chủ đề Tết"),0,-338,542,()=>StartCoroutine(ApplyTheme(SeasonWorld.Tet)),h:95);
        else Label(dialog,L("Tết theme active","Đang dùng chủ đề Tết"),0,-338,28,500,Mint);
        if(shop!=null) ActionButton(dialog,"Google Play",132,-466,305,shop,h:90);
        ActionButton(dialog,L("Back","Quay lại"),shop==null?0:-166,-466,shop==null?365:232,CloseDistrict,h:90);
    }

    void TetJournal()
    {
        Modal(L("Festival book","Sổ hội xuân"));
        backAction=TetMap;
        var p=TetEvent.Record;
        bool today=p.day==TetEvent.Day;
        int wins=today?p.wins:0, medals=today?p.medals:0;
        Label(dialog,L("First win per stage +5 coins","Thắng lần đầu mỗi màn +5 xu"),0,310,29,568,Gold);
        if(TetEvent.Free)
        {
            Label(dialog,L("Daily • +3 each • Resets at 00:00 UTC+7","Mỗi ngày • +3 xu/mục • Đặt lại 0h UTC+7"),0,240,26,578);
            string[] goals={L("Win once","Thắng 1 lần"),L("Win twice","Thắng 2 lần"),L("Earn 4 medals","Đạt 4 huy chương")};
            for(int i=0;i<3;i++)
            {
                bool done=today && (p.missionMask & (1<<i))!=0;
                FestivalLayer(dialog,"mission_card",0,174-i*58,526,56).preserveAspect=false;
                if(done) FestivalLayer(dialog,"fx_envelope",211,174-i*58,52,52);
                Label(dialog,goals[i]+"     "+(done ? L("+3 paid","+3 đã nhận") :
                    i==2 ? medals+"/4" : wins+"/"+(i+1)),0,174-i*58,27,562,done?Mint:Cream);
            }
        }
        else Label(dialog,L("Daily quests return during Tết","Nhiệm vụ ngày trở lại vào dịp Tết"),0,166,28,560);
        string[] names=L("Apricot blossom|Peach blossom|Kumquat|Rice cake|Lantern|Lotus lantern|Lucky envelope|Lucky coin|Jade|Drum|Firework|Golden goat",
            "Hoa mai|Hoa đào|Quất|Bánh chưng|Đèn lồng|Hoa đăng|Lì xì|Đồng xu|Ngọc bích|Trống hội|Pháo hoa|Dê vàng").Split('|');
        Label(dialog,DistrictName(),0,-36,32,566,Gold);
        for(int i=0;i<4;i++)
        {
            int slot=district*4+i;
            bool found=(p.collection & 1<<slot)!=0;
            int x=(i%2==0?-1:1)*143, y=-118-i/2*135;
            var item=FestivalLayer(dialog,"treasure_"+(slot+1).ToString("00"),x,y,88,88);
            if(!found) item.color=new Color(.41f,.38f,.48f,.84f);
            Label(dialog,found?names[slot]:L("Stage ","Màn ")+(district*6+i+1)+"  •  ?",x,y-60,28,271,found?Mint:Cream);
        }
        ActionButton(dialog,L("Back","Quay lại"),0,-381,386,TetMap);
    }

    void PlayTet(int stage)
    {
        if(loading) return;
        if(TetEvent.Puzzle(stage) is SealPuzzle puzzle)
        {
            if(scene!="menu") { pendingSeal=stage; Go("menu"); return; }
            OpenSeal(puzzle);
            return;
        }
        if(!TetEvent.Accessible || (stage>TetEvent.Record.Open && !TetEvent.RescuePreview(stage)) ||
            !AdventureArt.EnterEvent() || !ChallengeRun.BeginTet(stage))
        {
            if(scene!="menu") { Go("menu"); return; }
            AdventureArt.ReturnHome();
            TetHub();
            return;
        }
        Go("game");
    }
}

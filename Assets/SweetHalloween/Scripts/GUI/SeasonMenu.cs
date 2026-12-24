using GhostBubble;
using UnityEngine;

public sealed partial class VillageScreen
{
    int district;
    string FestivalStatus() => TetEvent.Preview ? L("QA preview • Tết 2027","Bản thử QA • Tết 2027") :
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
        FestivalPortrait(217);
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
            FestivalPortrait(195);
            Label(dialog,FestivalStatus(),0,11,31,580,Gold);
            if(shop!=null)
                ActionButton(dialog,L("Play • Buy or restore","Play • Mua hoặc khôi phục"),0,-113,551,shop,h:96);
            else Label(dialog,L("Progress kept • Permanent access unavailable","Giữ tiến trình • Chưa mở bán vĩnh viễn"),0,-84,26,586);
            ActionButton(dialog,L("Back","Quay lại"),0,-271,385,Build);
            return;
        }
        Label(dialog,FestivalStatus()+"   •   "+record.Total+"/54",0,311,28,575,Gold);
        Label(dialog,DistrictName(),0,211,32,382);
        ActionButton(dialog,"‹",-249,211,105,()=>{ district--; TetMap(); },h:87,skin:"Round",glyph:"arrow_left",enabled:district>0);
        ActionButton(dialog,"›",249,211,105,()=>{ district++; TetMap(); },h:87,skin:"Round",glyph:"arrow_right",enabled:district<2);
        for(int j=0;j<6;j++)
        {
            int stage=district*6+j+1;
            bool open=stage<=record.Open || SealPreview(stage);
            int best=record.stars[stage-1];
            string caption=(stage%6==0 ? "Boss " : TetEvent.Puzzle(stage)!=null ? L("Seal ","Ấn ") : "")+stage;
            if(stage>record.Open && open) caption="QA "+stage;
            if(best>0) caption+=" · "+best+"/3";
            var b=ActionButton(dialog,open ? caption : "",(j%3-1)*202,85-j/3*117,194,
                ()=>PlayTet(stage),stage==record.Open,h:104,enabled:open);
            if(!open) Picture(b.transform,"level_tile_locked_purple",0,0,78);
        }
        ActionButton(dialog,L("Quests & treasures","Nhiệm vụ và báu vật"),0,-163,542,TetJournal,h:95);
        if(AdventureArt.Current!=SeasonWorld.Tet)
            ActionButton(dialog,L("Apply Tết theme","Dùng chủ đề Tết"),0,-276,542,()=>StartCoroutine(ApplyTheme(SeasonWorld.Tet)),h:95);
        else Label(dialog,L("Tết theme active","Đang dùng chủ đề Tết"),0,-276,28,500,Mint);
        if(shop!=null) ActionButton(dialog,"Google Play",132,-395,305,shop,h:90);
        ActionButton(dialog,L("Back","Quay lại"),shop==null?0:-166,-395,shop==null?365:232,Build,h:90);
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
            Label(dialog,found?names[slot]:L("Stage ","Màn ")+(district*6+i+1)+"  •  ?",(i%2==0?-1:1)*140,-128-i/2*75,28,271,found?Mint:Cream);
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
        if(!TetEvent.Accessible || stage>TetEvent.Record.Open || !AdventureArt.EnterEvent() || !ChallengeRun.BeginTet(stage))
        {
            if(scene!="menu") { Go("menu"); return; }
            AdventureArt.ReturnHome();
            TetHub();
            return;
        }
        Go("game");
    }
}

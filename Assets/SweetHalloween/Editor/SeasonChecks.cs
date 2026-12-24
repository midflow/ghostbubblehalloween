using System;
using System.Collections.Generic;
using GhostBubble;
using UnityEngine;

public static class SeasonChecks
{
    static void Check(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException("Season: "+message);
    }

    public static void Run()
    {
        var tet=SeasonWorld.Vietnam;
        var library=new SeasonLibrary();
        string first=SeasonWorld.Spring;
        Check(!tet.Live(tet.Start-1) && tet.Live(tet.Start) && tet.Live(tet.End-1) &&
            !tet.Live(tet.End) && tet.DaysLeft(tet.Start)==28 && tet.DaysLeft(tet.End-1)==1,"UTC+7 boundaries");
        var next=new SeasonWorld(tet.Id,100,300,first,"new");
        Check(next.CanPlay("new",100,library) && next.CanPlay(first,100,library) &&
            !next.CanPlay("unreleased",100,library) && !next.CanPlay(first,300,library),"season return");
        library.Register("one",first);
        library.Register("two","new");
        library.Register("bundle",first,"new");
        library.Switch("a");
        Check(!library.Ready && !library.CanOffer("one"),"offline store");
        Check(library.Reconcile("a",new[]{"two","two"}) && !library.CanOffer("two") &&
            library.CanOffer("one") && !library.CanOffer("bundle") && library.Returning(next) &&
            next.CanPlay("new",300,library) && !next.CanPlay(first,300,library),"independent expansion");
        var quote=library.Quote(next,"one","€1,99","example",true);
        Check(quote.HasValue && library.StillAvailable(quote.Value,quote) &&
            !library.StillAvailable(quote.Value,library.Quote(next,"one","€2,99","example",true)) &&
            !library.StillAvailable(quote.Value,library.Quote(next,"one","€1,99","changed",true)) &&
            !library.Quote(next,"bundle","bundle","example",false).HasValue,"stale price or duplicate");
        library.Switch("b");
        Check(!library.StillAvailable(quote.Value,quote),"account quote isolation");
        Check(!library.Reconcile("a",new[]{"one"}) && !library.Owns("new"),"late account result");
        Check(library.Reconcile("b",new[]{"bundle"}) && library.Owns(first) && library.Owns("new") &&
            !library.Reconcile("b",null) && library.Owns(first),"bundle and failed fetch");
        Check(library.Reconcile("b",Array.Empty<string>()) && !library.Owns(first),"revocation");
        var cloud=new MemoryPlatform{Account="a"};
        var sync=new ProfileSync(cloud);
        var deviceA=new Profile{owner="a"};
        var deviceB=new Profile{owner="a"};
        deviceA.Tet.Settle(1,2,500,7,true);
        deviceB.Tet.Settle(1,2,500,8,true);
        Check(sync.Push(deviceA).Result==ServiceResult.Success && sync.Push(deviceB).Result==ServiceResult.Conflict,
            "conflicting reward days with equal wallets");
        var p=new Profile {coins=137};
        p.stars[3]=2;
        var restored=ProfileStore.Decode(ProfileStore.Encode(p),"guest");
        var chapter=restored.Tet;
        Check(chapter.Open==1 && chapter.Settle(1,2,1300,1,true)==8 && chapter.Open==2,"first clear");
        Check(chapter.Settle(1,2,1200,1,true)==6 && chapter.Settle(1,1,20,1,true)==0 &&
            chapter.missionMask==7 && chapter.scores[0]==1300,"daily idempotency");
        Check(chapter.Settle(1,3,1400,0,true)==0 && chapter.Settle(1,3,1400,2,false)==0 &&
            chapter.Settle(1,3,1400,2,true)==3,"daily rollover and archive");
        var layouts=new HashSet<string>();
        int bosses=0;
        for(int stage=1;stage<=TetEvent.Count;stage++)
        {
            var row=TetEvent.Stage(stage);
            Check(layouts.Add(row[4]),"repeated layout "+stage);
            if(row[0]=="Boss") bosses++;
            if(stage>1) Check(chapter.Settle(stage,3,500,2,false)==5,"archive "+stage);
        }
        chapter.invited=true;
        var loaded=ProfileStore.Decode(ProfileStore.Encode(restored),"guest");
        Check(bosses==3 && loaded.Tet.invited && loaded.Tet.Total==54 && loaded.Tet.collection==4095 &&
            loaded.Tet.Open==18 && loaded.stars[3]==2 && loaded.coins==137 && loaded.modeWins==0,"save isolation");
        loaded.seasons=new[]{loaded.Tet,loaded.Tet};
        Check(!loaded.Valid("guest"),"duplicate chapter");
        Debug.Log("GBA09_SEASON_CHECKS passed stages=18 bosses=3 treasures=12");
    }
}

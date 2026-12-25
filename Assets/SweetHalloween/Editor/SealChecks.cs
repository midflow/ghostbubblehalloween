using System;
using System.Linq;
using GhostBubble;
using UnityEngine;

static class SealChecks
{
    static void Check(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException("Seal regression "+reason);
    }
    public static void Run()
    {
        string[] categories={"Easy","Normal","Hard","DualPuzzle","DualBoss","UniquePuzzle","UniqueBoss"};
        string[] groups={"1,2,7","3,8,13","4,9,11,14,16","5,17","6,12","10,15","18"};
        for(int i=0;i<categories.Length;i++)
            Check(string.Join(",",Enumerable.Range(1,18).Where(n=>TetEvent.Difficulty(n)==categories[i]))==groups[i],"tiers");
        foreach(int id in new[]{5,6,10,12,15,17,18})
        {
            var b=TetEvent.Puzzle(id);
            Check(b.Total==b.Budget && b.CanSwap(b.Start()),"budget "+id);
            var session=new SealSession(b);
            session.Select(true,0);
            var p=new Profile{owner="guest"};
            p.Tet.KeepSeal(id,session.Encode());
            var encoded=ProfileStore.Encode(p);
            var read=ProfileStore.Decode(encoded,p.owner);
            var resumed=SealSession.Restore(b,read.Tet.SavedSeal(id));
            Check(resumed!=null && resumed.Swap && resumed.State.Key==session.State.Key,"save");
            resumed.Shoot(-1);
            Check(resumed.State.Current==b.Ammo[0] && resumed.State.Trades==b.Swaps-1 &&
                resumed.State.Count==b.Total && !b.End(resumed.State),"miss cannot auto-end");
            while(!b.End(resumed.State)) resumed.Shoot(-1);
            Check(resumed.State.Turn==b.Budget && resumed.State.Count>0 && !b.End(b.Start()),"retry");
            Check(SealSession.Restore(b,session.Encode().Replace(":"+b.Revision+":",":99:"))==null &&
                SealSession.Restore(b,"bad")==null && SealSession.Restore(b,resumed.Encode())==null,"revision");
            var old=new SealSession(SealPuzzle.Parse(Resources.Load<TextAsset>("TetSealsF2").text)[id]);
            old.Shoot(-1);
            var resumedOld=TetEvent.ResumeSeal(b,old.Encode());
            Check(resumedOld!=null && resumedOld.Board.Revision==1 && resumedOld.State.Key==old.State.Key,"legacy");
            bool illegal=false;
            try {session.Select(false,3);} catch(InvalidOperationException) {illegal=true;}
            Check(illegal,"unearned combo");
        }
        var fight=TetEvent.Puzzle(18);
        var angry=fight.Start();
        angry.Towers=0x2222;
        Check(fight.Enraged(angry) && fight.Fire(angry,-1,false,0).Trades==angry.Trades-1,"rage penalty");
        Debug.Log("GBA09_SEAL_CHECKS passed stages=7");
    }
}

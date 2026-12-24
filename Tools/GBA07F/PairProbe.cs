#if GB_QA05
using System.Collections;
using UnityEngine;

// Only invoked from CupProbe on an explicitly seeded emulator run.
internal static class PairProbe
{
    public static int Pair;
    public static IEnumerator Check(mainscript game)
    {
        int a=Pair/10,b=Pair%10;
        Pair=0;
        if(a<1 || b<a || b>6 || !Christmas.Active || game.Specials.Save()!=0) yield break;
        var first=(SpecialKind)a;
        var second=(SpecialKind)b;
        var shots=LevelData.LimitAmount;
        var model=game.creatorBall.Board.Model;
        var initial=model.Fingerprint();
        if(!game.Specials.Grant(first) || !game.Specials.Grant(second)) yield break;
        game.ToggleSpecial(0);
        Debug.Log($"PAIR_READY {a}{b} {OriginalSpells.SpriteFor(VillageArt.Special(first)).name} {OriginalSpells.SpriteFor(VillageArt.Special(second)).name}");
        float end=Time.realtimeSinceStartup+22;
        bool pulse=false;
        int target=-1;
        while(Time.realtimeSinceStartup<end)
        {
            bool live=false;
            if(game.Session.Sequence>0)
            {
                foreach(var line in game.GetComponentsInChildren<LineRenderer>())
                    if(line.name=="Special trail" && line.loop && line.widthMultiplier>0) live=true;
                pulse|=live;
                if(game.Specials.LastFirst==first && game.Specials.LastSecond==second &&
                    !game.Specials.Pending && game.Specials.Save()==0 &&
                    game.Session.Sequence==1 && LevelData.LimitAmount==shots-1 &&
                    game.LastAttachment>=0 && model.Fingerprint()!=initial)
                    target=game.LastAttachment;
                if(target>=0 && pulse && !live)
                {
                    Debug.Log($"PAIR_DONE {a}{b} target={target} pulse=clean");
                    yield break;
                }
            }
            yield return null;
        }
        Debug.LogError($"PAIR_TIMEOUT {a}{b} target={target} pulse={pulse}");
    }
}
#endif

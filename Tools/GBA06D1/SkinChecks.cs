using System;
using System.Linq;
using UnityEngine;

public static class SkinChecks
{
    static void Check(bool value,string name)
    {
        if(!value) throw new InvalidOperationException(name);
    }

    public static void Run()
    {
        ThemeChecks.Run();
        Check(AdventureArt.ResolvePreference("tet_viet")=="lunar_new_year","alias");
        Check(!SeasonSkin.Prepare("missing",false,out _),"unknown");
        Check(!SeasonSkin.Prepare("christmas",false,out _),"incomplete");
        foreach(string id in SeasonSkin.Worlds)
        {
            var profile=JsonUtility.FromJson<SeasonSkin.Profile>(Resources.Load<TextAsset>("D1Preview/"+id+"/skin").text);
            Check(SeasonSkin.Valid(profile,id),id);
            foreach(var item in profile.assets)
            {
                var sprite=Resources.Load<Sprite>("D1Preview/"+id+"/"+item.slot.Replace('.','_'));
                Check(sprite && sprite.rect.width==item.width && sprite.rect.height==item.height &&
                    Mathf.Approximately(sprite.pixelsPerUnit,item.ppu),id+":"+item.slot);
            }
            Check(profile.assets.Select(x=>x.slot).Distinct().Count()==16,id);
            profile.version=0;
            Check(!SeasonSkin.Valid(profile,id),"old version");
            profile.version=1;
            profile.lanes[1]=profile.lanes[0];
            Check(!SeasonSkin.Valid(profile,id),"overlap");
        }
        // Measured pre-fix AVD bounds in top-left pixels.
        foreach(var (top,bottom,request) in new[] {(1058,1162,120),(1378,1482,120),(1051,1155,120)})
        {
            Vector2 result=CupDepth.Band(-bottom,-top,request);
            Check(result.x+100*result.y/120 < -top && result.x-20*result.y/120 > -bottom,"cup clipping");
        }
        Debug.Log("D1_BINDINGS PASS 4 sets 64 sprites, IDs, sizes, PPU, legacy, alias and invalid layouts");
    }
}

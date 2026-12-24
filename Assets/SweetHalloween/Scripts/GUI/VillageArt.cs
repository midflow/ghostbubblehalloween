using System.Collections.Generic;
using UnityEngine;

public static class VillageArt
{
    static readonly Dictionary<string, Sprite> cache = new();
    public static string Special(SpecialKind kind) => kind switch
    {
        SpecialKind.Pumpkin => "special_pumpkin_bomb",
        SpecialKind.Rocket => "special_witch_rocket",
        SpecialKind.Thunder => "special_thunder_spell",
        SpecialKind.Rainbow => "special_rainbow_orb",
        SpecialKind.Ghost => "special_ghost_orb",
        SpecialKind.Inferno => "special_inferno_ball",
        _ => null
    };

    // Drop static roots before a single-scene load. Unity keeps sprites still
    // referenced by the outgoing scene until that scene is actually unloaded.
    public static void ReleaseSceneArt() { cache.Clear(); AdventureArt.Clear(); }

    public static Sprite Load(string id)
    {
        if(string.IsNullOrEmpty(id)) return null;
        if(cache.TryGetValue(id,out var resident) && resident) return resident;
        if(id=="menu_pumpkin_village" && AdventureArt.Current==GhostBubble.SeasonWorld.Tet &&
            (Resources.Load<Sprite>("Seasons/"+GhostBubble.SeasonWorld.Tet+"/bg_menu") ?? SeasonSkin.Find("stage")) is Sprite festival) return cache[id]=festival;
        if(ThemeArt.Resolve(id) is Sprite replacementArt) return cache[id]=replacementArt;
        if(id.StartsWith("bubble_") && AdventureArt.Assist)
        {
            var assist=AdventureArt.Optional("assist."+ColorName(id)) ?? AdventureArt.Optional("assist_"+id,"shared");
            if(assist) return cache[id]=assist;
        }
        var replacement=SeasonSkin.Find(Semantic(id)) ?? AdventureArt.Optional(Semantic(id)) ?? AdventureArt.Get(id);
        if(replacement) return cache[id]=replacement;
        return cache[id]=Legacy(id);
    }

    internal static string ColorName(string id) => id switch {
        "bubble_blue_moon"=>"blue","bubble_green_leaf"=>"green","bubble_red_heart"=>"red",
        "bubble_purple_star"=>"purple","bubble_yellow_sun"=>"yellow",_=>id
    };
    public static string Semantic(string id) => id switch {
        "gameplay_pumpkin_village"=>"stage","anchor_rail"=>"rail","character_boo_happy"=>"mascot","shooter_pumpkin"=>"shooter",
        "score_cup_pumpkin"=>"cup.front","button_primary_orange"=>"button.primary",
        "button_secondary_purple"=>"button.secondary","panel_purple_witch"=>"panel",
        _ when id.StartsWith("bubble_")=>"normal."+ColorName(id),
        _ when id.StartsWith("special_")=>"special."+id.Substring(8),
        _=>id
    };

    public static bool Validate(string id)
    {
        if(id==GhostBubble.SeasonWorld.Tet) return TetEvent.Installed;
        if(id=="christmas") return ThemeArt.Valid();
        if(id==AdventureArt.Original)
            return Legacy("menu_pumpkin_village") && Legacy("gameplay_pumpkin_village") &&
                Legacy("logo_ghost_bubble") && Legacy("shooter_pumpkin") && Legacy("score_cup_pumpkin");
        return AdventureArt.Optional("bg_menu",id) && AdventureArt.Optional("bg_gameplay",id)
            && AdventureArt.Optional("thumbnail",id) && AdventureArt.Optional("shooter",id)
            && AdventureArt.Optional("boo_happy",id) && AdventureArt.Get("logo_wordmark",id)
            && (Screen.width<Screen.height || AdventureArt.Optional("bg_wide",id));
    }

    internal static Sprite Legacy(string id)
    {
        string key="legacy:"+id;
        if (!cache.TryGetValue(key, out var sprite) || sprite == null)
        {
            bool candidate = id.StartsWith("special_") || id is "menu_pumpkin_village" or
                "gameplay_pumpkin_village" or "logo_ghost_bubble" or "score_cup_pumpkin" or
                "anchor_rail" or "bonus_creature_blue" or "level_tile_available_purple" or "level_tile_locked_purple";
            cache[key] = sprite = Resources.Load<Sprite>((candidate ? "GlossyV04/" : "GlossyV02/") + id);
        }
        return sprite;
    }

    public static Sprite Bubble(BallColor color) => color switch
    {
        BallColor.blue => Load("bubble_blue_moon"),
        BallColor.green => Load("bubble_green_leaf"),
        BallColor.red => Load("bubble_red_heart"),
        BallColor.violet => Load("bubble_purple_star"),
        BallColor.yellow => Load("bubble_yellow_sun"),
        BallColor.centerball => Load("character_boo_happy"),
        _ => null
    };
}

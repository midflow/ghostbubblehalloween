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
        var replacement=AdventureArt.Get(id);
        if(replacement) return replacement;
        if (!cache.TryGetValue(id, out var sprite) || sprite == null)
        {
            bool candidate = id.StartsWith("special_") || id is "menu_pumpkin_village" or
                "gameplay_pumpkin_village" or "logo_ghost_bubble" or "score_cup_pumpkin" or
                "anchor_rail" or "bonus_creature_blue" or "level_tile_available_purple" or "level_tile_locked_purple";
            cache[id] = sprite = Resources.Load<Sprite>((candidate ? "GlossyV04/" : "GlossyV02/") + id);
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

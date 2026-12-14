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

    public static Sprite Load(string id)
    {
        if (!cache.TryGetValue(id, out var sprite) || sprite == null)
        {
            bool candidate = id.StartsWith("special_") || id is "menu_pumpkin_village" or
                "gameplay_pumpkin_village" or "logo_ghost_bubble" or "score_cup_pumpkin" or
                "anchor_rail" or "bonus_creature_blue" or "level_tile_available_purple" or "level_tile_locked_purple";
            cache[id] = sprite = Resources.Load<Sprite>((candidate ? "GlossyV04/" : "GlossyV02/") + id);
        }
        return sprite;
    }

    // Keep the collider and animated parent untouched, including any mirrored motion.
    public static void ReplaceCreature(Transform parent)
    {
        var source = parent.GetComponentInChildren<SpriteRenderer>();
        var art = Load("bonus_creature_blue");
        if (!source || !art) return;
        var visual = new GameObject("Bonus creature").AddComponent<SpriteRenderer>();
        visual.sprite = art;
        visual.sortingLayerID = source.sortingLayerID;
        visual.sortingOrder = source.sortingOrder;
        visual.transform.position = source.bounds.center;
        visual.transform.localScale = Vector3.one * (.67f / art.bounds.size.x);
        visual.transform.SetParent(parent,true);
        source.forceRenderingOff = true;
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

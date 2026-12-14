using System.Collections.Generic;
using UnityEngine;

public static class VillageArt
{
    static readonly Dictionary<string, Sprite> cache = new();
    public static Sprite Load(string id)
    {
        if (!cache.TryGetValue(id, out var sprite) || sprite == null)
            cache[id] = sprite = Resources.Load<Sprite>((id == "Night" ? "Village/" : "GlossyV02/") + id);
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

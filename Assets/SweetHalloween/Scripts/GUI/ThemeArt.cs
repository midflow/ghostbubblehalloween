using UnityEngine;

internal static class ThemeArt
{
    internal const string Christmas = "christmas";
    const string Faces = "Seasons/G07Faces/";
    internal static Sprite Spell(string id)
    {
        if (string.IsNullOrEmpty(id) || !id.StartsWith("special_")) return VillageArt.Load(id);
        return SeasonSkin.Find(VillageArt.Semantic(id)) ?? (Winter ? Get(id) : Resources.Load<Sprite>("Seasons/G07Spells/" + id)) ?? VillageArt.Load(id);
    }

    // Keep the old neutral underlay under wax and stone in Pumpkin Village.
    internal static void Protect(SpriteRenderer renderer)
    {
        if (AdventureArt.Current != AdventureArt.Original || !renderer.sprite) return;
        string name = renderer.sprite.name;
        if (!name.StartsWith("normal_") && !name.StartsWith("assist_")) return;
        var legacy = name.Substring(7) switch {
            "blue"=>"bubble_blue_moon", "green"=>"bubble_green_leaf",
            "red"=>"bubble_red_heart", "purple"=>"bubble_purple_star",
            "yellow"=>"bubble_yellow_sun", _=>null
        };
        if (legacy != null) renderer.sprite = VillageArt.Legacy(legacy);
    }

    internal static bool Winter => AdventureArt.Current == Christmas && SeasonSkin.Active == null;
    internal static Sprite Get(string key) => Resources.Load<Sprite>("Seasons/G07F/" + key);

    internal static bool Valid() => Resources.Load<TextAsset>("Seasons/G07F/complete");

    internal static Sprite Resolve(string id)
    {
        if (AdventureArt.Current == AdventureArt.Original && id.StartsWith("bubble_"))
            return Resources.Load<Sprite>(Faces + (AdventureArt.Assist ? "assist_" : "normal_") + VillageArt.ColorName(id));
        if (!Winter) return null;
        if (id.StartsWith("special_")) return Get(id);
        string key = id switch {
            "gameplay_pumpkin_village" => "bg_gameplay",
            "menu_pumpkin_village" => "bg_menu",
            "logo_ghost_bubble" => "logo",
            "character_boo_happy" => "boo",
            "shooter_pumpkin" => "cannon",
            "anchor_rail" => "rail",
            "score_cup_pumpkin" => "cup",
            "panel_purple_witch" => "panel_night",
            "button_secondary_purple" => "button_red",
            "bubble_blue_moon" => "bubble_blue",
            "bubble_green_leaf" => "bubble_green",
            "bubble_red_heart" => "bubble_red",
            "bubble_purple_star" => "bubble_purple",
            "bubble_yellow_sun" => "bubble_yellow",
            _ => null
        };
        return key == null ? null : Get(key);
    }

    internal static void Gun(SpriteRenderer shooter)
    {
        void Layer(string key,int order,float w,float h,float y)
        {
            var part=new GameObject(key).AddComponent<SpriteRenderer>();
            part.transform.SetParent(shooter.transform,false);
            part.sprite=Get(key);
            part.sortingLayerID=shooter.sortingLayerID;
            part.sortingOrder=order;
            var bounds=shooter.sprite.bounds.size;
            part.transform.localPosition=Vector3.up*(y*bounds.y);
            part.transform.localScale=new Vector3(w*bounds.x/part.sprite.bounds.size.x,h*bounds.y/part.sprite.bounds.size.y,1);
        }
        Layer("cup_contact",-2,.87f,.70f,-.088f);
        Layer("cannon_front",1,1,1,0);
    }
}

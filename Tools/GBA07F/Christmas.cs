#if GB_QA05 || UNITY_EDITOR
using UnityEngine;

internal static class Christmas
{
    internal static bool Enabled;
    internal static bool Active => Enabled && AdventureArt.Current == "christmas" && SeasonSkin.Active == null;
    internal static Sprite Get(string key) => Resources.Load<Sprite>("Seasons/G07F/" + key);

    internal static bool Valid()
    {
        if (Resources.Load<TextAsset>("Seasons/G07F/complete")) return true;
        Debug.LogWarning("G07F missing pack, keeping Original");
        return false;
    }

    internal static Sprite Resolve(string id)
    {
        string key = id switch {
            "gameplay_pumpkin_village" => "bg_gameplay",
            "menu_pumpkin_village" => "bg_menu",
            "logo_ghost_bubble" => "logo",
            "character_boo_happy" => "boo",
            "shooter_pumpkin" => "cannon",
            "anchor_rail" => "rail",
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
#endif

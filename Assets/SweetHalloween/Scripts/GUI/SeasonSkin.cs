using System;
using System.Collections.Generic;
using UnityEngine;

// One complete gameplay set. Optional chrome stays on the host UI.
public static class SeasonSkin
{
    [Serializable] public class Binding
    {
        public string slot;
        public int width,height;
        public float ppu;
    }
    [Serializable] public class Profile
    {
        public int version;
        public string id,accent;
        public float[] lanes;
        public float mouth,depth,width,mouthX,radiusX,radiusY;
        public Binding[] assets;
    }
    public static string Canonical(string id) => id=="tet_viet" ? "lunar_new_year" : id;
    public static readonly string[] Worlds={"classic","halloween","lunar_new_year","christmas"};
    static readonly string[] Required={"normal.red","normal.blue","normal.green","normal.yellow","normal.purple",
        "special.pumpkin_bomb","special.witch_rocket","special.thunder_spell","special.rainbow_orb",
        "special.ghost_orb","special.inferno_ball","cup.back","cup.front","shooter","mascot","obstacle.stone"};
    public sealed class Set
    {
        public Profile Data;
        public Color Accent;
        public readonly Dictionary<string,Sprite> Images=new();
        public bool Preview;
    }
    public static bool Installed(string id) => Array.IndexOf(Worlds,id)>=0 && Resources.Load<TextAsset>("Seasons/"+id+"/skin");
    public static Sprite Thumbnail(string id) => Installed(id) ? Resources.Load<Sprite>("Seasons/"+id+"/thumbnail") : null;
    public static Set Active {get;private set;}
    public static Sprite Find(string slot) => Active!=null && slot!=null && Active.Images.TryGetValue(slot,out var image) ? image : null;

    public static bool Valid(Profile p,string id)
    {
        if(p==null || p.id!=id || p.version!=1 || Array.IndexOf(Worlds,id)<0 ||
           p.assets==null || p.lanes==null || p.lanes.Length!=5 ||
           !(p.width>=.12f && p.width<=.18f && p.mouth>=.1f && p.mouth<=.42f &&
             p.depth>p.mouth && p.depth<=.95f)) return false;
        float last=-1;
        foreach(float x in p.lanes)
        {
            if(!(x>=p.width/2 && x<=1-p.width/2 && x-last>=p.width)) return false;
            last=x;
        }
        return true;
    }

    public static bool Prepare(string id,bool preview,out Set result)
    {
        result=null;
        if(id=="christmas") return !preview && ThemeArt.Valid();
        if(id==AdventureArt.Original) return !preview;
        if(Array.IndexOf(Worlds,id)<0) return false;
        string root="Seasons/";
#if GB_QA05
        if(preview && !Installed(id)) root="D1Preview/";
#else
        if(preview) return false;
#endif
        root+=id+"/";
        var json=Resources.Load<TextAsset>(root+"skin");
        if(!json) return !preview && id!="christmas";
        try
        {
            var p=JsonUtility.FromJson<Profile>(json.text);
            if(!Valid(p,id)) return false;
            var set=new Set{Data=p,Preview=preview};
            if(!ColorUtility.TryParseHtmlString(p.accent,out set.Accent)) return false;
            foreach(var row in p.assets)
            {
                if(row==null || string.IsNullOrEmpty(row.slot) || row.slot.Contains("/") || row.slot.Contains("\\") ||
                   row.slot.Contains("..") || set.Images.ContainsKey(row.slot)) return false;
                var image=Resources.Load<Sprite>(root+row.slot.Replace('.','_'));
                if(!image || image.rect.width!=row.width || image.rect.height!=row.height ||
                    !Mathf.Approximately(image.pixelsPerUnit,row.ppu)) return false;
                set.Images.Add(row.slot,image);
            }
            foreach(var slot in Required) if(!set.Images.ContainsKey(slot)) return false;
            if(!preview && (!set.Images.ContainsKey("stage") || !set.Images.ContainsKey("cup.plate"))) return false;
            if(p.radiusX>0 && (p.radiusX>.4f || p.radiusY<=0 || p.radiusY>=p.mouth ||
                p.mouthX-p.radiusX<=0 || p.mouthX+p.radiusX>=1 || p.mouth+p.radiusY>=p.depth ||
                set.Images.Count!=49 || !set.Images.ContainsKey("ground") || !set.Images.ContainsKey("rail"))) return false;
            if(set.Images["cup.front"].rect.size!=set.Images["cup.back"].rect.size) return false;
            result=set;
            return true;
        }
        catch(Exception e) { Debug.LogWarning("Skin rejected "+id+" "+e.GetType().Name); return false; }
    }
    internal static void Bind(Set set)
    {
        Active=set;
        VillageArt.ReleaseSceneArt();
    }
#if GB_QA05
    public static bool Preview(string id)
    {
        if(id=="off") return Restore();
        if(!Prepare(Canonical(id),true,out var set)) return false;
        Bind(set);
        Debug.Log("D1_PREVIEW "+set.Data.id);
        return true;
    }
    static bool Restore()
    {
        if(!Prepare(AdventureArt.Current,false,out var set)) return false;
        Bind(set);
        return true;
    }
#endif
}

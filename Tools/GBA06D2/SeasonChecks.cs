using System;
using UnityEngine;
using UnityEditor;
using System.IO;

public static class SeasonChecks
{
    // Gemini supplied symbols only. Bake each over the matching full-resolution
    // ball once, so the board, falling copy and launcher all use one sprite.
    static void ComposeAssist()
    {
        const string assets="Assets/SweetHalloween/Resources/Seasons/";
        foreach(string id in SeasonSkin.Worlds)
        foreach(string color in new[]{"red","green","blue","purple","yellow"})
        {
            string source=assets+id+"/normal_"+color+".png";
            string target=assets+id+"/assist_"+color+".png";
            var body=new Texture2D(2,2,TextureFormat.RGBA32,false);
            var mask=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!body.LoadImage(File.ReadAllBytes(source)) ||
                   !mask.LoadImage(File.ReadAllBytes(target)) ||
                   body.width!=416 || body.height!=416 || mask.width!=416 || mask.height!=416)
                    throw new InvalidDataException(source);
                var pixels=body.GetPixels32();
                var signs=mask.GetPixels32();
                int changed=0;
                for(int i=0;i<pixels.Length;i++)
                {
                    if(signs[i].a==0) continue;
                    byte alpha=pixels[i].a;
                    pixels[i]=Color32.Lerp(pixels[i],signs[i],signs[i].a/255f);
                    pixels[i].a=alpha;
                    changed++;
                }
                if(changed<100 || changed>pixels.Length/2) throw new InvalidDataException(color);
                body.SetPixels32(pixels);
                body.Apply(false);
                File.WriteAllBytes(target,body.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(body);
                UnityEngine.Object.DestroyImmediate(mask);
            }
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    public static void Run()
    {
        if(!Application.dataPath.EndsWith("/Builds/G04/sdk/Assets")) throw new Exception("Guest only");
        ComposeAssist();
        if(AdventureArt.Themes.Length!=5 || AdventureArt.ResolvePreference("")!="original" ||
           !SeasonSkin.Prepare("original",false,out var original) || original!=null) throw new Exception("Original");
        foreach(string id in SeasonSkin.Worlds)
        {
            if(!SeasonSkin.Prepare(id,false,out var set) || set==null || set.Images.Count!=49)
                throw new Exception("Missing skin "+id);
            if(set.Images["ground"].pivot.y!=0 || set.Images["cup.plate"].border.x!=44 ||
               set.Images["cup.front"]==set.Images["cup.back"]) throw new Exception("Metadata "+id);
            var p=set.Data;
            if(p.depth-.32f*p.radiusX<=p.mouth+p.radiusY) throw new Exception("Visible endpoint "+id);
            Debug.Log("D2_CHECK "+id+" 49 bindings, lip "+p.mouth+" end "+p.depth);
        }
    }
}

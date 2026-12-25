using System;
using UnityEngine;
using UnityEditor;
using System.IO;

public static class ReleaseArt
{
    // Gemini supplied symbols only. Bake each over the matching full-resolution
    // ball once, so the board, falling copy and launcher all use one sprite.
    static void ComposeAssist(string id="G07Faces")
    {
        const string assets="Assets/SweetHalloween/Resources/Seasons/";
        foreach(string color in new[]{"red","green","blue","purple","yellow"})
        {
            string source=assets+id+"/normal_"+color+".png";
            string target=assets+id+"/assist_"+color+".png";
            var body=new Texture2D(2,2,TextureFormat.RGBA32,false);
            var mask=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!body.LoadImage(File.ReadAllBytes(source)) ||
                   !mask.LoadImage(File.ReadAllBytes("Masks/"+color+".png")) ||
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
        ComposeAssist();
        const string root="Assets/SweetHalloween/Resources/Seasons/";
        string[] sprites=Directory.GetFiles(root,"*.png",SearchOption.AllDirectories);
        int extra=0;
        bool productionTet=Environment.GetEnvironmentVariable("GB_PRODUCTION_COMMERCE")=="1";
        if(Environment.GetEnvironmentVariable("GB_QA_TET")=="1" || productionTet)
        {
            const string tet=GhostBubble.SeasonWorld.Tet;
            bool isolatedInternal=Environment.GetEnvironmentVariable("GB_INTERNAL_TET")=="1" &&
                Environment.GetEnvironmentVariable("GB_INTERNAL_RC")=="1" &&
                Environment.GetEnvironmentVariable("GB_TEST_CHECKOUT")=="1" &&
                File.Exists("Assets/TetPlay.cs");
            bool festival=Environment.GetEnvironmentVariable("GB_G09G_ART")=="1";
            bool guest=Environment.GetEnvironmentVariable("GB_QA05")=="1";
            if((productionTet && (!festival || guest || isolatedInternal)) ||
                (festival && !productionTet && (guest==isolatedInternal ||
                Environment.GetEnvironmentVariable("GB_PRODUCTION_FREE")=="1")))
                throw new InvalidDataException("Festival requires an isolated Guest, Internal or Production build");
            extra=festival?94:49;
            if((Environment.GetEnvironmentVariable("GB_QA05")!="1" && !isolatedInternal && !productionTet) ||
                Directory.GetFiles(root+tet,"*.png",SearchOption.AllDirectories).Length!=extra)
                throw new InvalidDataException("Unexpected Tết build or sprite inventory");
            ComposeAssist(tet);
            if(!SeasonSkin.Prepare(tet,false,out var skin) || skin==null || skin.Images.Count!=49)
                throw new InvalidDataException("Incomplete Tết set");
            Debug.Log($"GBA09 Tết {extra} slots validated");
        }
        if(sprites.Length-extra!=45 || LevelData.CampaignLength!=150 ||
           !VillageArt.Validate("original") || !VillageArt.Validate("christmas"))
            throw new InvalidDataException("RC inventory");
        for (int i=1;i<=150;++i)
            if(!Resources.Load<TextAsset>("Levels/"+i)) throw new InvalidDataException("Level "+i);
        foreach(string path in sprites)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!sprite || sprite.texture.isReadable ||
               (path.Contains("/G07Faces/") && (sprite.rect.size!=Vector2.one*416 ||
                sprite.pixelsPerUnit!=560 || sprite.pivot!=Vector2.one*208)))
                throw new InvalidDataException(path);
        }
        Debug.Log("GBA08 45 sprites and 150 levels validated");
        ReleaseExport.Run();
    }
}

// [UNITY-SKILL:SPRITEATLAS]
// Staged QA host only. Manifest groups stay separate across seasons.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;

public sealed class AdventureAtlas : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;
    public void OnPreprocessBuild(BuildReport report)
    {
        if (Environment.GetEnvironmentVariable("GB_ART_ATLAS")=="1") Generate();
    }

    public static void Check()
    {
        ApplySettings();
        IntegrationChecks.Run();
    }

    public static void ApplySettings()
    {
        if (!Application.dataPath.EndsWith("/Builds/G04/sdk/Assets"))
            throw new InvalidOperationException("Isolated ART03 host required");
        int count=0;
        foreach (var line in File.ReadAllLines("textures.tsv"))
        {
            var fields=line.Split('\t');
            if (!fields[0].StartsWith("Assets/SweetHalloween/Resources/") || fields[0].Contains(".."))
                throw new InvalidDataException(fields[0]);
            var importer=(TextureImporter)AssetImporter.GetAtPath(fields[0]);
            var settings=importer.GetPlatformTextureSettings("Android");
            var format=Enum.Parse<TextureImporterFormat>(fields[1]);
            var b=fields.Skip(2).Select(int.Parse).ToArray();
            var border=new Vector4(b[0],b[1],b[2],b[3]);
            if (settings.overridden && settings.format==format && importer.spriteBorder==border) continue;
            settings.overridden=true;
            settings.format=format;
            importer.SetPlatformTextureSettings(settings);
            importer.spriteBorder=border;
            importer.SaveAndReimport();
            count++;
        }
        Debug.Log($"ART04 texture overrides={count}");
    }

    public static void Generate()
    {
        if (!Application.dataPath.EndsWith("/Builds/G04/sdk/Assets"))
            throw new InvalidOperationException("Isolated ART03 host required");
        EditorSettings.spritePackerMode=SpritePackerMode.SpriteAtlasV2;
        if (EditorSettings.spritePackerMode!=SpritePackerMode.SpriteAtlasV2)
            throw new BuildFailedException("Sprite Packer V2 unavailable");
        const string dir="Assets/AdventureAtlases";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets","AdventureAtlases");
        var rows=File.ReadAllLines("atlas.tsv").Select(x=>x.Split('\t')).ToArray();
        int total=0;
        foreach(var group in rows.GroupBy(row=>row[0]))
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(group.Key,"^GBA_[a-z_]+$"))
                throw new InvalidDataException(group.Key);
            var sprites=group.Select(row=>AssetDatabase.LoadAssetAtPath<Sprite>(row[2])).ToArray();
            if (sprites.Any(s=>!s)) throw new InvalidDataException(group.Key);
            var path=dir+"/"+group.Key+".spriteatlasv2";
            var asset=new SpriteAtlasAsset();
            asset.Add(sprites);
            SpriteAtlasAsset.Save(asset,path);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            var pack=importer.packingSettings;
            pack.enableRotation=false;
            pack.enableTightPacking=false;
            pack.padding=4;
            pack.enableAlphaDilation=true;
            importer.packingSettings=pack;
            var tex=importer.textureSettings;
            tex.filterMode=FilterMode.Bilinear;
            tex.generateMipMaps=false;
            importer.textureSettings=tex;
            var android=importer.GetPlatformSettings("Android");
            android.name="Android";
            android.overridden=true;
            android.maxTextureSize=4096;
            android.format=Enum.Parse<TextureImporterFormat>(group.Select(row=>row[1]).Distinct().Single());
            importer.SetPlatformSettings(android);
            importer.includeInBuild=true;
            importer.SaveAndReimport();
            total+=sprites.Length;
        }
        Debug.Log($"ART04 atlas sprites={total} groups={rows.Select(row=>row[0]).Distinct().Count()}");
    }
}

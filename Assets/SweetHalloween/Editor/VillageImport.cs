using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public sealed class VillageImport : AssetPostprocessor, IPreprocessBuildWithReport
{
    const string Folder = "Assets/SweetHalloween/Resources/Village/";
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report)
    {
        if ((report.summary.options & BuildOptions.Development) == 0 &&
            Array.Exists(Directory.GetFiles(Folder, "*.png"), p => Path.GetFileName(p) != "Night.png"))
            throw new BuildFailedException("Art Starter v0.1 is restricted to internal development builds. Replace the pack before release.");
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder, StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        // Existing metadata carries stable IDs. Avoid rewriting the file on every QA import.
        if (!importer.importSettingsMissing) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = Path.GetFileName(assetPath).StartsWith("bubble_") ? 560 :
            assetPath.EndsWith("character_boo_happy.png") ? 590 : 100;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.sRGBTexture = true;
        importer.isReadable = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }

    [Serializable] class Pack { public Entry[] assets; }
    [Serializable] class Entry { public string file, sha256; public int[] canvas_px, visible_bbox_px; }
    public static void Check()
    {
        var pack = JsonUtility.FromJson<Pack>(File.ReadAllText("docs/ArtStarter/manifest.json"));
        if (pack.assets.Length != 9) throw new Exception("Missing art");
        using var digest = SHA256.Create();
        foreach (var entry in pack.assets)
        {
            string path = Folder + Path.GetFileName(entry.file);
            string hash = BitConverter.ToString(digest.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (hash != entry.sha256 || sprite == null || sprite.texture.width != entry.canvas_px[0] ||
                sprite.texture.height != entry.canvas_px[1] || sprite.pivot != sprite.rect.size / 2 ||
                sprite.texture.isReadable || sprite.texture.mipmapCount != 1 || sprite.texture.filterMode != FilterMode.Bilinear)
                throw new Exception("Invalid sprite " + path);
            if (entry.file.Contains("bubble_"))
            {
                float diameter = (entry.visible_bbox_px[2] - entry.visible_bbox_px[0]) / sprite.pixelsPerUnit;
                if (diameter < .65f || diameter > .67f) throw new Exception("Grid fit " + path);
            }
        }
        Debug.Log("VILLAGE_ART verified 9 sprite hashes, pivots, texture dimensions and grid fit");
    }
}

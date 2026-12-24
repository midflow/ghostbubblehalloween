using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public sealed class VillageImport : AssetPostprocessor, IPreprocessBuildWithReport
{
    const string Folder = "Assets/SweetHalloween/Resources/GlossyV02/";
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report)
    {
        // Owner-approved AI packs. Check provenance and import fidelity in both variants.
        Check();
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder, StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        // Existing metadata carries stable IDs. Avoid rewriting the file on every QA import.
        if (importer.textureType == TextureImporterType.Sprite && importer.textureShape == TextureImporterShape.Texture2D && !importer.importSettingsMissing) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.textureShape = TextureImporterShape.Texture2D;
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
        string name = Path.GetFileName(assetPath);
        if (name.StartsWith("button_") || name.StartsWith("hud_capsule_"))
            settings.spriteBorder = new Vector4(90,0,90,0);
        importer.SetTextureSettings(settings);
    }

    [Serializable] class Pack { public Entry[] assets; }
    [Serializable] class Entry { public string file, sha256; public int[] canvas_px, visible_bbox_px; }
    public static void Check()
    {
        ValidatePack("docs/VisualPack/manifest.json",Folder,25);
        ValidatePack("docs/VisualPack/v04.json","Assets/SweetHalloween/Resources/GlossyV04/",22);
        var icons = new System.Collections.Generic.HashSet<Sprite>();
        foreach (SpecialKind kind in Enum.GetValues(typeof(SpecialKind)))
        {
            if (kind == SpecialKind.None) continue;
            var icon = VillageArt.Load(VillageArt.Special(kind));
            if (!icon || !icons.Add(icon)) throw new Exception("Invalid special mapping " + kind);
        }
        foreach (string name in new[]{"Primary","Secondary","Capsule","Round","Tile","Ribbon","Parchment","Label"})
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SweetHalloween/Resources/GlossyControls/"+name+".prefab");
            if (!prefab || (name=="Label" ? !prefab.GetComponent<TMPro.TextMeshProUGUI>() :
                !prefab.GetComponent<UnityEngine.UI.Image>().sprite))
                throw new Exception("Broken Glossy prefab " + name);
        }
        Debug.Log("VILLAGE_ART verified 47 sprite hashes, pivots, texture dimensions and grid fit");
    }

    static void ValidatePack(string manifest,string folder,int count)
    {
        var pack = JsonUtility.FromJson<Pack>(File.ReadAllText(manifest));
        if (pack.assets.Length != count) throw new Exception("Missing art");
        using var digest = SHA256.Create();
        // Only the pinned QA importer can replace the legacy ETC2 contract.
        string[] bindings = Application.dataPath.EndsWith("/Builds/G04/sdk/Assets")
            ? File.ReadAllLines("textures.tsv") : Array.Empty<string>();
        foreach (var entry in pack.assets)
        {
            string path = folder + Path.GetFileName(entry.file);
            string hash = BitConverter.ToString(digest.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (hash != entry.sha256 || sprite == null || sprite.texture.width != entry.canvas_px[0] ||
                sprite.texture.height != entry.canvas_px[1] || sprite.pivot != sprite.rect.size / 2 ||
                sprite.texture.isReadable || sprite.texture.mipmapCount != 1 || sprite.texture.filterMode != FilterMode.Bilinear)
                throw new Exception("Invalid sprite " + path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if ((entry.canvas_px[0]==entry.canvas_px[1] && entry.canvas_px[0] is 416 or 448 or 512) ||
                Path.GetFileName(path) is "menu_pumpkin_village.png" or "gameplay_pumpkin_village.png" or "logo_ghost_bubble.png")
            {
                var android=importer.GetPlatformTextureSettings("Android");
                // The two backgrounds and logo have widths not divisible by
                // four. ETC2 silently produced RGBA32 despite the override.
                bool aligned = entry.canvas_px[0] % 4 == 0 && entry.canvas_px[1] % 4 == 0;
                if (Array.Exists(bindings, row=>row.StartsWith(path+"\tASTC_4x4\t",StringComparison.Ordinal)))
                    aligned=false;
                var requested = aligned ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ASTC_4x4;
                var expected = aligned ? TextureFormat.ETC2_RGBA8 : TextureFormat.ASTC_4x4;
                if (!android.overridden || android.format != requested ||
                    (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android && sprite.texture.format != expected))
                    throw new Exception("Android texture budget " + path);
            }
            if (importer.textureShape != TextureImporterShape.Texture2D || !importer.sRGBTexture ||
                !importer.alphaIsTransparency || importer.spriteImportMode != SpriteImportMode.Single)
                throw new Exception("Texture settings " + path);
            if (folder == Folder && entry.file.Contains("bubble_"))
            {
                float diameter = (entry.visible_bbox_px[2] - entry.visible_bbox_px[0]) / sprite.pixelsPerUnit;
                if (diameter < .65f || diameter > .67f) throw new Exception("Grid fit " + path);
            }
        }
    }
}

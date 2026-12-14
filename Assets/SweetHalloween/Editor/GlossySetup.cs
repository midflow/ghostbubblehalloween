using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using TMPro;

public static class GlossySetup
{
    const string Root = "Assets/SweetHalloween/Resources/GlossyControls/";
    [MenuItem("Tools/Ghost Bubble/Rebuild Glossy controls")]
    public static void Create()
    {
        Directory.CreateDirectory(Root);
        AssetDatabase.Refresh();
        foreach (string name in new[]{"Primary", "Secondary", "Capsule", "Round", "Tile", "Ribbon", "Parchment", "Label", "Glyph"})
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            try
            {
                if (name == "Glyph")
                {
                    var overlay = go.AddComponent<UnityEngine.UI.Image>();
                    overlay.preserveAspect = true;
                    overlay.raycastTarget = false;
                }
                else if (name == "Label")
                {
                    var text = go.AddComponent<TextMeshProUGUI>();
                    text.alignment = TextAlignmentOptions.Center;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.enableAutoSizing = true;
                    text.raycastTarget = false;
                    text.text = "";
                }
                else
                {
                    var image = go.AddComponent<UnityEngine.UI.Image>();
                    image.preserveAspect = true;
                    string id = name switch
                    {
                        "Primary" => "button_primary_orange", "Secondary" => "button_secondary_purple",
                        "Tile" => "level_tile_gold", "Round" => "round_button_purple",
                        "Ribbon" => "ribbon_purple", "Parchment" => "panel_parchment_pumpkin",
                        _ => "hud_capsule_purple_gold"
                    };
                    image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/SweetHalloween/Resources/GlossyV02/" + id + ".png");
                    if (!image.sprite) throw new Exception(id);
                    image.raycastTarget = name is "Primary" or "Secondary" or "Tile" or "Round";
                    if (image.raycastTarget)
                    {
                        var button = go.AddComponent<UnityEngine.UI.Button>();
                        button.targetGraphic = image;
                        var colors = button.colors;
                        colors.pressedColor = new Color(.82f,.75f,.92f);
                        colors.disabledColor = new Color(.78f,.74f,.82f,1);
                        colors.fadeDuration = .08f;
                        button.colors = colors;
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(go,Root + name + ".prefab",out bool ok);
                if (!ok) throw new Exception(name);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
        AssetDatabase.SaveAssets();
        VillageImport.Check();
    }
}

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class OriginalAudit
{
    public static void Run()
    {
        if(!Application.dataPath.EndsWith("/Builds/G04/sdk/Assets")) throw new Exception("isolated host only");
        using var output = new StreamWriter(Environment.GetEnvironmentVariable("G07_REPORT"));
        foreach(var p in Resources.LoadAll<GameObject>("GlossyControls"))
        {
            var i=p.GetComponent<Image>();
            var button=p.GetComponent<UnityEngine.UI.Button>();
            output.WriteLine($"{p.name} | {p.GetComponent<RectTransform>().sizeDelta} | {AssetDatabase.GetAssetPath(i ? i.sprite : null)} | {(i ? i.type.ToString() : "-")} | aspect={i && i.preserveAspect} | {(button ? button.transition.ToString() : "-")}");
            if(button) output.WriteLine(JsonUtility.ToJson(button.colors));
        }
        foreach(string folder in new[]{"GlossyV02","GlossyV03","GlossyV04"})
        foreach(var s in Resources.LoadAll<Sprite>(folder))
            output.WriteLine($"{folder}/{s.name} | {s.rect.size} | pivot={s.pivot} | ppu={s.pixelsPerUnit} | border={s.border} | texture={s.texture.format} | packed={s.packed}");
    }
}

using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.IO;

public static class FrameAudit
{
    static string Hierarchy(Transform t) => (t.parent ? Hierarchy(t.parent) : "") + "/" + t.name;
    static string Source(Object o) => o ? o.name + "|" + AssetDatabase.GetAssetPath(o) : "";
    public static void Dump(Camera cam, RenderTexture target, string scene, Rect safe)
    {
        var root = System.Environment.GetEnvironmentVariable("G07_FRAMES");
        if (string.IsNullOrEmpty(root)) return;
        var path = Path.Combine(root, scene + "-" + target.width + "x" + target.height);
        if (File.Exists(path+".tsv")) return;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        var old = RenderTexture.active;
        var tex = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try {
            RenderTexture.active = target;
            tex.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            tex.Apply();
            File.WriteAllBytes(path+".png",tex.EncodeToPNG());
        } finally { RenderTexture.active = old; Object.DestroyImmediate(tex); }
        using var w = File.CreateText(path+".tsv");
        w.WriteLine("path\ttype\tenabledInHierarchy\tsource\toverrideOrEffective\ttexture\tmaterial\tcolor\trenderTint\tinheritedAlpha\tmaskCount\tdepth\tlayer\tcornersBottomLeftPx\tsafe");
        foreach(var g in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
            var p = new Vector3[4];
            g.rectTransform.GetWorldCorners(p);
            var corners = string.Join(" ",System.Array.ConvertAll(p,v=>RectTransformUtility.WorldToScreenPoint(g.canvas && g.canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : cam,v).ToString("F2")));
            var src = g is Image i ? Source(i.sprite) : g is TMPro.TMP_Text t ? Source(t.font) : Source(g.mainTexture);
            w.WriteLine($"{Hierarchy(g.transform)}\t{g.GetType().Name}\t{g.isActiveAndEnabled}\t{src}\t{(g is Image im ? Source(im.overrideSprite) : "")}\t{Source(g.mainTexture)}\t{Source(g.materialForRendering)}\t{g.color}\t{g.canvasRenderer.GetColor()}\t{g.canvasRenderer.GetInheritedAlpha()}\t{g.GetComponentsInParent<Mask>().Length+g.GetComponentsInParent<RectMask2D>().Length}\t{g.depth}\t{g.gameObject.layer}\t{corners}\t{safe}");
        }
        foreach(var s in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            w.WriteLine($"{Hierarchy(s.transform)}\tSpriteRenderer\t{s.enabled && s.gameObject.activeInHierarchy}\t{Source(s.sprite)}\t\t{Source(s.sprite ? s.sprite.texture : null)}\t{Source(s.sharedMaterial)}\t{s.color}\t\t\t{s.maskInteraction}\t{s.sortingOrder}\t{s.sortingLayerName}\t{cam.WorldToScreenPoint(s.bounds.min)} {cam.WorldToScreenPoint(s.bounds.max)}\t{safe}");
    }
}

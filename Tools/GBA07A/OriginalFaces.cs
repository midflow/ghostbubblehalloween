#if GB_QA05
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Only staged in the isolated Guest. Never persist a preference or alter the selected skin.
internal static class OriginalFaces
{
    static readonly string[] Names = { "blue", "green", "red", "purple", "yellow" };
    static Sprite[] faces;
    static bool requested, compare;
    static bool Active => requested && AdventureArt.Current == AdventureArt.Original && SeasonSkin.Active == null;

    internal static void Configure(AndroidJavaObject intent)
    {
        requested = intent.Call<bool>("getBooleanExtra", "gba07", false);
        compare = intent.Call<bool>("getBooleanExtra", "gba07Pair", false);
        Debug.Log("G07 request=" + requested);
    }

    static bool Load()
    {
        if (faces != null) return true;
        var pending = new Sprite[10];
        for (int i = 0; i < pending.Length; ++i)
        {
            string slot = (i < 5 ? "normal_" : "assist_") + Names[i % 5];
            Sprite s = Resources.Load<Sprite>("Seasons/G07Faces/" + slot);
            if (!s || s.rect.size != Vector2.one * 416 || s.pivot != Vector2.one * 208 || s.pixelsPerUnit != 560)
            {
                Debug.LogError("G07 fallback A, invalid slot " + slot);
                requested = false;
                return false;
            }
            pending[i] = s;
        }
        faces = pending;
        Debug.Log("G07 ready 5+5");
        return true;
    }

    internal static Sprite Face(BallColor color)
    {
        int i = (int)color - 1;
        return i >= 0 && i < 5 && Active && Load() ? faces[i + (AdventureArt.Assist ? 5 : 0)] : null;
    }

    // Covered tiles can start as tinted normal renderers. Keep the old underlay until uncovered.
    internal static void Protect(SpriteRenderer renderer)
    {
        if (!Active || faces == null) return;
        int i = System.Array.IndexOf(faces, renderer.sprite);
        if (i >= 0) renderer.sprite = VillageArt.BaseBubble((BallColor)(1 + i % 5));
    }

    static Texture2D ReadFrame()
    {
        var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0, false);
        return image;
    }

    // Explicit screenshot probe only. Capture rendered frames, never composite screenshots.
    internal static IEnumerator Pair()
    {
        if (!compare || !Active || faces == null) yield break;
        compare = false;
        // Let the intro message and randomly timed bonus-creature entrances finish.
        // Nothing in this probe pauses the clock or modifies gameplay state.
        yield return new WaitForSecondsRealtime(5);
        yield return new WaitForEndOfFrame();
        var originals = new Dictionary<SpriteRenderer, Sprite>();
        var colors = new HashSet<int>();
        var b = ReadFrame();
        Texture2D a = null;
        try
        {
            foreach (var r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                int i = System.Array.IndexOf(faces, r.sprite);
                if (i < 0) continue;
                colors.Add(i % 5);
                originals.Add(r, r.sprite);
                Protect(r);
            }
            yield return new WaitForEndOfFrame();
            a = ReadFrame();
        }
        finally
        {
            foreach (var item in originals)
                if (item.Key) item.Key.sprite = item.Value;
            if (!a) Object.Destroy(b);
        }
        try
        {
            File.WriteAllBytes(Path.Combine(Application.persistentDataPath, "g07A.png"), a.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(Application.persistentDataPath, "g07B.png"), b.EncodeToPNG());
            Debug.Log($"G07 pair {originals.Count} faces {colors.Count} colors assist={AdventureArt.Assist}");
        }
        finally { Object.Destroy(a); Object.Destroy(b); }
    }
}
#endif

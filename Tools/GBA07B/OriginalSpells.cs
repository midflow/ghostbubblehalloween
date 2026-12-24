using UnityEngine;

// Compiled only in the optional, isolated Guest export.
internal static class OriginalSpells
{
    static readonly Sprite[] art = new Sprite[6];
    static bool enabled, ready;
    static int fixture;

    internal static void Configure(AndroidJavaObject intent)
    {
        enabled = intent.Call<bool>("getBooleanExtra", "gba07b", true);
        // Controlled slots are only for an explicitly launched replay on a disposable AVD.
        if (intent.Call<bool>("getBooleanExtra", "artReplay", false) &&
            intent.Call<int>("getIntExtra", "qaStage", 0) == 7 &&
            SystemInfo.deviceModel.ToLowerInvariant().Contains("sdk"))
            fixture = intent.Call<int>("getIntExtra", "spellFixture", 0);
        Debug.Log("G07B request=" + enabled);
    }

    static bool Available()
    {
        if (!enabled || AdventureArt.Current != AdventureArt.Original || SeasonSkin.Active != null)
            return false;
        if (ready) return true;
        for (int i = 0; i < art.Length; ++i)
        {
            string key = VillageArt.Special((SpecialKind)(i + 1));
            var sprite = Resources.Load<Sprite>("Seasons/G07Spells/" + key);
            if (!sprite || sprite.rect.size != Vector2.one * 512 ||
                sprite.pivot != Vector2.one * 256 || sprite.pixelsPerUnit != 100)
            {
                Debug.LogError("G07B missing or invalid " + key);
                enabled = false;
                System.Array.Clear(art, 0, art.Length);
                return false;
            }
            art[i] = sprite;
        }
        Debug.Log("G07B ready 6");
        return ready = true;
    }

    internal static Sprite SpriteFor(string id)
    {
        if (id != null && id.StartsWith("special_", System.StringComparison.Ordinal) && Available())
            for (int i = 0; i < art.Length; ++i)
                if (VillageArt.Special((SpecialKind)(i + 1)) == id) return art[i];
        return VillageArt.Load(id);
    }

    internal static void Probe(mainscript game)
    {
        if (fixture < 1 || fixture > 3 || !Available() || game.Specials.Save() != 0) return;
        int first = fixture * 2 - 1;
        fixture = 0;
        for (int i = first; i <= first + 1; ++i)
        {
            var kind = (SpecialKind)i;
            if (!game.Specials.Grant(kind)) throw new System.InvalidOperationException("QA grant");
            Debug.Log("G07B fixture " + kind + " " + SpriteFor(VillageArt.Special(kind)).name);
        }
    }
}

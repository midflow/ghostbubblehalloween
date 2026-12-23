using System.Collections;
using System.Collections.Generic;
using System.Xml;
using UnityEngine;

public static class SpecialDisplay
{
    public static StageRules ReadStage(int level)
    {
        var xml = Resources.Load<TextAsset>("Levels/" + level);
        if (!xml || (!xml.text.Contains("COVERS") && !xml.text.Contains("GOALS"))) return new StageRules();
        var document = new XmlDocument { XmlResolver = null };
        document.LoadXml(xml.text);
        string Value(string key) => document.SelectSingleNode($"/map/properties/property[@name='{key}']/@value")?.Value ?? "";
        return new StageRules(Value("COVERS"), Value("GOALS"));
    }

    public static void Rune(ball bubble, BoardRune kind)
    {
        var sprite = ThemeArt.Spell(kind switch
        {
            BoardRune.Bomb => "special_pumpkin_bomb",
            BoardRune.Line => "special_witch_rocket",
            BoardRune.Prism => VillageArt.Special(SpecialKind.Rainbow),
            _ => "star_gold"
        });
        if (!sprite) return;
        var renderer = new GameObject(kind.ToString()).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(bubble.transform,false);
        renderer.transform.localPosition = new Vector3(.07f,.04f,-.1f);
        var source = bubble.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder+4;
        renderer.transform.localScale = Vector3.one*(.41f/sprite.bounds.size.x);
    }

    public static void MarkTarget(ball bubble)
    {
        var star = VillageArt.Load("star_gold");
        if (!star) return;
        var source = bubble.GetComponent<SpriteRenderer>();
        var marker = new GameObject("Collectible star").AddComponent<SpriteRenderer>();
        marker.transform.SetParent(bubble.transform,false);
        marker.transform.localPosition = new Vector3(.11f,.10f,-.09f);
        marker.sprite = star;
        marker.sortingLayerID = source.sortingLayerID;
        marker.sortingOrder = source.sortingOrder + 3;
        marker.transform.localScale = Vector3.one * (.32f / star.bounds.size.x);
    }

    public static void Cover(ball bubble, int tile)
    {
        var sprite = bubble.GetComponent<SpriteRenderer>();
        var mark = bubble.transform.Find("StageCover");
        if (tile <= 5)
        {
            if (mark) mark.gameObject.SetActive(false);
            bubble.GetComponent<ColorBallScript>().SetColor((BallColor)tile);
            sprite.color = Color.white;
            return;
        }
        bubble.tag = "empty";
        ThemeArt.Protect(sprite);
        var label = mark ? mark.GetComponent<TextMesh>() : new GameObject("StageCover").AddComponent<TextMesh>();
        label.gameObject.SetActive(true);
        label.transform.SetParent(bubble.transform, false);
        label.transform.localPosition = new Vector3(0, 0, -0.08f);
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 48;
        label.characterSize = 0.1f;
        label.fontStyle = FontStyle.Bold;
        var renderer = label.GetComponent<MeshRenderer>();
        renderer.sortingLayerID = sprite.sortingLayerID;
        renderer.sortingOrder = sprite.sortingOrder + 2;
        (label.text, sprite.color) = CoverRules.Kind(tile) switch
        {
            CoverKind.Frozen => ("*", new Color(0.43f, 0.84f, 1)),
            CoverKind.Web => ("#", new Color(0.6f, 0.53f, 0.74f)),
            CoverKind.Lock => ("K", new Color(1, 0.73f, 0.33f)),
            CoverKind.Curse => ("!", new Color(0.74f, 0.22f, 0.54f)),
            CoverKind.Mystery => ("?", new Color(0.4f, 0.24f, 0.8f)),
            CoverKind.Shield => ("II", new Color(0.27f, 0.58f, 0.82f)),
            CoverKind.Portal => ("O", new Color(0.29f, 0.75f, 0.61f)),
            CoverKind.Barrier => ("<>", new Color(0.79f, 0.41f, 0.24f)),
            _ => ("", Color.white)
        };
        var overlay = label.transform.Find("Skin");
        var prisoner = label.transform.Find("Prisoner");
        if (overlay) overlay.gameObject.SetActive(false);
        if (prisoner) prisoner.gameObject.SetActive(false);
        if(AdventureArt.Available || SeasonSkin.Active!=null)
        {
            string slot=CoverRules.Kind(tile) switch {
                CoverKind.Frozen=>"obstacle_ice_full",CoverKind.Shield=>"obstacle_armor",
                CoverKind.Lock=>"obstacle_locked_overlay",CoverKind.Web=>"obstacle_chain_overlay",_=>null};
            var skin=AdventureArt.Optional("obstacle."+CoverRules.Kind(tile).ToString().ToLowerInvariant()) ?? AdventureArt.Get(slot);
            if (skin)
            {
                var cover = overlay ? overlay.GetComponent<SpriteRenderer>() : new GameObject("Skin").AddComponent<SpriteRenderer>();
                cover.transform.SetParent(label.transform, false);
                cover.sprite = skin;
                cover.sortingLayerID = sprite.sortingLayerID;
                cover.sortingOrder = sprite.sortingOrder + 1;
                cover.transform.localScale = Vector3.one * (.66f / Mathf.Max(skin.bounds.size.x, skin.bounds.size.y));
                cover.gameObject.SetActive(true);
                label.text = "";
            }
        }
        if (ChallengeRun.Mode==ChallengeMode.Boss && CoverRules.Kind(tile) is CoverKind.Shield or CoverKind.Frozen)
        {
            label.text=CoverRules.Kind(tile)==CoverKind.Shield ? "2" : "1";
            label.characterSize=.118f;
            sprite.color=new Color(.14f,.4f,.72f);
        }
        if (ChallengeRun.Mode==ChallengeMode.Rescue && CoverRules.Kind(tile)==CoverKind.Web)
        {
            var ghost = VillageArt.Load("character_boo_happy");
            if (!ghost) return;
            var icon = prisoner ? prisoner.GetComponent<SpriteRenderer>() : null;
            if (!icon)
            {
                icon = new GameObject("Prisoner").AddComponent<SpriteRenderer>();
                icon.transform.SetParent(label.transform,false);
            }
            icon.gameObject.SetActive(true);
            icon.sprite = ghost;
            icon.sortingLayerID = sprite.sortingLayerID;
            icon.sortingOrder = sprite.sortingOrder+3;
            icon.transform.localScale = Vector3.one*(.49f/ghost.bounds.size.x);
            label.text = "";
        }
    }

    static readonly Color[] colors =
    {
        Color.white, new(1, 0.55f, 0.07f), new(0.95f, 0.57f, 1), new(0.14f, 0.86f, 1),
        new(1, 0.98f, 0.37f), new(0.55f, 1, 0.81f), new(1, 0.23f, 0.12f)
    };

    public static void Feedback(SpecialInventory inventory)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (PlayerPrefs.GetInt("Haptic", 1) != 0) Handheld.Vibrate();
#endif
        var audio = SoundBase.Instance;
        if (!audio || PlayerPrefs.GetInt("Sound", 1) == 0) return;
        var cue = inventory.LastFirst switch
        {
            SpecialKind.Pumpkin => audio.Boom,
            SpecialKind.Rocket => audio.hit,
            SpecialKind.Thunder => audio.spark,
            SpecialKind.Rainbow => audio.scoringStar,
            SpecialKind.Ghost => audio.black_hole,
            SpecialKind.Inferno => audio.boiling,
            _ => audio.scoring
        };
        if (cue) audio.GetComponent<AudioSource>().PlayOneShot(cue);
    }

    public static void Cast(List<GameObject> cells, int impact, IReadOnlyCollection<int> hits,
                            int axis, SpecialKind first, SpecialKind second, SpriteRenderer source=null)
    {
        var origin = cells[impact].transform.position;
        bool reduced=PlayerPrefs.GetInt("ReducedMotion",0)!=0;
        if (AdventureFx.Cast(origin,first,second))
        {
            // Highlight only cells returned by the resolver. Leave room in the pool
            // for the lead, accent, combo and subsequent real pop notifications.
            if (!reduced)
            {
                int remaining=6;
                foreach (int cell in hits)
                {
                    if (cell==impact || cell<0 || cell>=cells.Count || !cells[cell]) continue;
                    AdventureFx.At("bubble_pop",cells[cell].transform.position);
                    if (--remaining==0) break;
                }
            }
            return;
        }
        if (reduced) return;
        if (!source) source = cells[impact].GetComponent<Grid>().Busy?.GetComponent<SpriteRenderer>();
        if (!source) return;
        var material = source.sharedMaterial;
        if (first == SpecialKind.Rocket || second == SpecialKind.Rocket)
        {
            var art = ThemeArt.Spell("special_witch_rocket");
            float angle = mainscript.Instance.Balls.eulerAngles.z - axis * 60f;
            if (art) mainscript.Instance.StartCoroutine(Launch(art, origin, angle, source.sortingLayerID));
        }
        mainscript.Instance.StartCoroutine(Pulse(origin, material, first, false));
        if (second != SpecialKind.None) mainscript.Instance.StartCoroutine(Pulse(origin, material, second, true));
        int budget = 14;
        foreach (int cell in hits)
        {
            if (cell == impact) continue;
            if (budget-- == 0) break;
            Vector3 end = cells[cell].transform.position;
            mainscript.Instance.StartCoroutine(Beam(origin, end, material, first, second));
        }
    }

    static IEnumerator Launch(Sprite art, Vector3 origin, float angle, int layer)
    {
        var flare = new GameObject("Witch Rocket").AddComponent<SpriteRenderer>();
        flare.sprite = art;
        flare.sortingLayerID = layer;
        flare.sortingOrder = 501;
        flare.transform.SetParent(mainscript.Instance.transform, false);
        flare.transform.rotation = Quaternion.Euler(0, 0, angle - 48f);
        var direction = Quaternion.Euler(0, 0, angle) * Vector3.right;
        float scale = 0.8f / Mathf.Max(art.bounds.size.x, art.bounds.size.y);
        Object.Destroy(flare.gameObject, 0.4f);
        for (float elapsed = 0; elapsed < 0.28f && flare; elapsed += Time.deltaTime)
        {
            float t = elapsed / 0.28f;
            flare.transform.position = origin + direction * (2.6f * t * t);
            flare.transform.localScale = Vector3.one * scale;
            flare.color = new Color(1, 1, 1, 1 - t * t);
            yield return null;
        }
        if (flare) Object.Destroy(flare.gameObject);
    }

    static LineRenderer Stroke(Material material, int count)
    {
        var line = new GameObject("Special trail").AddComponent<LineRenderer>();
        line.transform.SetParent(mainscript.Instance.transform, false);
        line.positionCount = count;
        line.sharedMaterial = material;
        line.sortingOrder = 500;
        line.numCapVertices = 3;
        Object.Destroy(line.gameObject, 0.55f);
        return line;
    }

    static IEnumerator Beam(Vector3 start, Vector3 end, Material material, SpecialKind a, SpecialKind b)
    {
        bool bolt = a == SpecialKind.Thunder || b == SpecialKind.Thunder;
        var line = Stroke(material, bolt ? 7 : 2);
        line.startColor = colors[(int)a];
        line.endColor = colors[(int)b];
        Vector3 offset = Vector3.Cross(end - start, Vector3.forward).normalized * 0.09f;
        float elapsed = 0;
        while (elapsed < 0.22f && line)
        {
            float t = elapsed / 0.22f;
            line.startWidth = 0.055f * (1 - t);
            line.endWidth = line.startWidth * 0.5f;
            for (int i = 0; i < line.positionCount; i++)
            {
                float u = i / (float)(line.positionCount - 1);
                var point = Vector3.Lerp(start, end, t * t + u * (Mathf.Min(1, 3 * t) - t * t));
                if (bolt && i > 0 && i < 6) point += offset * ((i & 1) == 0 ? 1 : -1);
                line.SetPosition(i, point);
            }
            yield return null;
            elapsed += Time.deltaTime;
        }
        if (line) Object.Destroy(line.gameObject);
    }

    static IEnumerator Pulse(Vector3 center, Material material, SpecialKind kind, bool outer)
    {
        if (outer) yield return new WaitForSeconds(0.075f);
        int sides = kind == SpecialKind.Rocket ? 6 : 36;
        var line = Stroke(material, sides);
        line.loop = true;
        line.startColor = colors[(int)kind];
        line.endColor = kind == SpecialKind.Rainbow ? Color.magenta : line.startColor;
        float elapsed = 0;
        while (elapsed < 0.32f && line)
        {
            float t = elapsed / 0.32f;
            line.widthMultiplier = 0.085f * (1 - t);
            float radius = (outer ? 1.65f : 1.12f) * Mathf.Sqrt(t);
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides + t;
                float flare = kind == SpecialKind.Inferno && (i & 1) == 0 ? 1.25f : 1;
                line.SetPosition(i, center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius * flare);
            }
            yield return null;
            elapsed += Time.deltaTime;
        }
        if (line) Object.Destroy(line.gameObject);
    }
}

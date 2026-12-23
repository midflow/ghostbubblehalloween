using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Plugins.SmartLevelsMap.Scripts;
using InitScriptName;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static partial class CampaignSmokeCheck
{
    static Sprite outgoingPanel;

    static void OpenMemoryProbe()
    {
        var screen = Object.FindFirstObjectByType<VillageScreen>();
        if (!screen) return; // Source-only presentation has no dynamic panel.
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(VillageScreen).GetMethod("Modal", flags).Invoke(screen, new object[]{"Panel lifecycle", null});
        outgoingPanel = (Sprite)typeof(VillageScreen).GetField("frame", flags).GetValue(screen);
        Require(outgoingPanel, "Missing runtime panel sprite");
    }

    private const string SessionKey = "GhostBubbleCampaignSmoke";
    static readonly bool CompareTrace = Environment.GetCommandLineArgs().Contains("-compareTrace");
    static readonly bool CastMatrix = Environment.GetCommandLineArgs().Contains("-castMatrix");
    private static readonly int[] Levels = UnityWinSearch.Enabled ? UnityWinSearch.Levels : CastMatrix ? Cases().Select((_,i)=>i%2==0 ? 56 : 70).ToArray() : CompareTrace
        ? new[] {32,38,48,53,33,37,41}
        : new[] { 1, 2, 48, 56, 70, 84, 99, 1, 2, 1, 1, 1, 1, 27, 56, 70, 1, 1 };
    private static readonly string[] IntegerPreferences =
    {
        "ReducedMotion",
        "OpenLevel", "Lauched", "Lifes", "Gems", "Music", "Sound",
        "FiveBallsBoost", "ColorBallBoost", "FireBallBoost",
        "Level.001.Completed", "Level.001.StarsCount", "Score1"
    };

    [Serializable]
    private sealed class Preferences
    {
        public bool[] Exists;
        public int[] Values;
        public bool HasDeadline;
        public string Deadline;
    }

    private static int levelIndex = -1;
    private static int sceneHandle;
    private static bool mapRequested;
    private static bool firstLevelStarted;
    private static bool roundedLevelStarted;
    private static bool waitingForLevelList;
    private static int expectedLivesAfterReturning;
    private static double deadline;
    private static double startAfter;
    private static bool stopping;

    public static void Run()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Start the campaign smoke check in a dedicated batch Editor without -quit.");

        var snapshot = new Preferences
        {
            Exists = IntegerPreferences.Select(PlayerPrefs.HasKey).ToArray(),
            Values = IntegerPreferences.Select(key => PlayerPrefs.GetInt(key)).ToArray(),
            HasDeadline = PlayerPrefs.HasKey("NextLifeUtc"),
            Deadline = PlayerPrefs.GetString("NextLifeUtc")
        };
        SessionState.SetString(SessionKey, JsonUtility.ToJson(snapshot));
        startAfter = EditorApplication.timeSinceStartup + 2;
        EditorApplication.update += EnterPlayAfterEditorStartup;
    }

    private static void EnterPlayAfterEditorStartup()
    {
        if (EditorApplication.isUpdating || EditorApplication.timeSinceStartup < startAfter)
            return;
        EditorApplication.update -= EnterPlayAfterEditorStartup;
        EditorSceneManager.OpenScene("Assets/SweetHalloween/Scenes/menu.unity");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void AttachAfterReload()
    {
        if (SessionState.GetString(SessionKey, "").Length == 0)
            return;

        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (EditorApplication.isPlaying)
            StartChecks();
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
            StartChecks();
        else if (state == PlayModeStateChange.EnteredEditMode)
            RestoreAndQuit();
    }

    private static void StartChecks()
    {
        Application.logMessageReceived -= OnRuntimeLog;
        Application.logMessageReceived += OnRuntimeLog;
        EditorApplication.update -= CheckScene;
        EditorApplication.update += CheckScene;
        deadline = EditorApplication.timeSinceStartup + 30;
    }

    private static void CheckScene()
    {
        try
        {
            Scene activeScene = SceneManager.GetActiveScene();
            Require(EditorApplication.timeSinceStartup < deadline,
                $"Timed out waiting for {(levelIndex < 0 ? "campaign map" : $"level {Levels[levelIndex]}")} in scene '{activeScene.path}'.");
            if (reviewEnabled) { ReviewTick(activeScene); return; }
            if (resumeExpected != null && activeScene.name == "menu")
            {
                if (activeScene.handle == sceneHandle) return;
                sceneHandle = activeScene.handle;
                Require(GhostBubble.Progress.Resume(), "resume from menu rejected");
                return;
            }
            if (waitingForLevelList)
            {
                if (activeScene.name != "map" || InitScript.Instance == null)
                    return;
                Require(InitScript.Instance.GetLife() == expectedLivesAfterReturning,
                    "Repeated List clicks refunded more than one life.");
                var menu = FindSettings();
                var list = OpenSettingsAndFindList(menu);
                list.onClick.Invoke();
                Require(!menu.gameObject.activeSelf && SceneManager.GetActiveScene().handle == activeScene.handle,
                    "List must close settings on the existing map.");
                waitingForLevelList = false;
                Debug.Log("CAMPAIGN_SMOKE Settings List: game returns to map once; map closes settings and stays open");
            }
            else if (levelIndex < 0)
            {
                if (!mapRequested)
                {
                    var music = GameObject.Find("Music")?.GetComponent<AudioSource>();
                    Require(music && music.clip && music.loop && music.mute == (PlayerPrefs.GetInt("Music",1)==0),
                        "Menu music provider missing or out of sync");
                    CheckFullscreenLayout(Camera.main, "menu", "PlayMain", "GameObject/Logo");
                    OpenMemoryProbe();
                    mapRequested = true;
                    SceneManager.LoadScene("map");
                    return;
                }
                if (activeScene.name != "map")
                    return;
                if (!ReferenceEquals(outgoingPanel, null))
                {
                    Require(!outgoingPanel, "Menu panel sprite survived direct scene transition");
                    Debug.Log("CAMPAIGN_SMOKE released runtime panel on direct menu to map");
                    outgoingPanel = null;
                }
                var markers = Object.FindObjectsByType<MapLevel>(FindObjectsSortMode.None).OrderBy(marker => marker.Number).ToArray();
                var map = Object.FindFirstObjectByType<LevelsMap>();
                if (map == null || map.CharacterLevel == null)
                    return;
                // The 99 serialized markers remain intact. The QA journey additionally
                // supplies 150 distinct authored coordinates, including the original IDs.
                bool journey = LevelData.CampaignLength==150;
                Require(markers.Select(marker => marker.Number).SequenceEqual(Enumerable.Range(1, journey ? 99 : LevelData.CampaignLength)),
                    $"Map marker IDs are incorrect. Found {markers.Length} markers, highest ID {markers.LastOrDefault()?.Number}.");
                var mover = Object.FindFirstObjectByType<WaypointsMover>();
                int lastLegacyWaypoint = mover.Path.Waypoints.IndexOf(markers[54].PathPivot);
                Require(lastLegacyWaypoint >= 0 && mover.Path.Waypoints.Skip(lastLegacyWaypoint).Take(45)
                    .SequenceEqual(markers.Skip(54).Select(marker => marker.PathPivot)), "Walking route 55–99 is not contiguous.");
                CheckPortraitAndMapZoom(map.MapCamera);
                if (journey)
                {
                    var ui=Object.FindFirstObjectByType<VillageScreen>();
                    Require(ui && (AdventureArt.Available ? ui.ValidateJourney() : ui.ValidateChapterGrid()), "Incomplete virtual campaign map");
                }
                Debug.Log("CAMPAIGN_SMOKE map: all 99 markers and the walking route 55–99 are present");
            }
            else
            {
                var controller = mainscript.Instance;
                if (activeScene.handle == sceneHandle || controller == null || controller.currentLevel != Levels[levelIndex]
                    || GamePlay.Instance == null)
                    return;

                int level = controller.currentLevel;
                if (UnityWinSearch.Enabled)
                {
                    if (!UnityWinSearch.Tick(controller,ref deadline,ref differences)) return;
                    if (UnityWinSearch.SearchAgain) goto reload;
                    goto advance;
                }
                if (CastMatrix)
                {
                    if (!CheckCast(controller)) return;
                    goto advance;
                }
                if (CompareTrace)
                {
                    if (!Replay(controller)) return;
                    goto advance;
                }
                if (levelIndex >= 7)
                {
                    if (resumeExpected != null)
                    {
                        if (!VerifyResume(controller)) return;
                    }
                    else
                    {
                        if (!awaitingSnapshot && !ExerciseShot(controller)) return;
                        if (levelIndex == 7 || levelIndex == 8)
                        {
                            awaitingSnapshot = true;
                            if (controller.creatorBall.Moving) return;
                            GhostBubble.Progress.Capture(true);
                            var profile = GhostBubble.Progress.Current;
                            if (profile.session == null) return;
                            Require(GhostBubble.Progress.ValidCheckpoint(profile.session), "rejected live checkpoint");
                            if (levelIndex == 7)
                            {
                                profile.energy = GhostBubble.Progress.MagicCost;
                                Require(GhostBubble.Progress.PrepareSpell(0) && profile.energy == 0 &&
                                    profile.session.effects == controller.Specials.Save(), "companion charge not checkpointed");
                                Require(!GhostBubble.Progress.PrepareSpell(0), "companion double charge");
                            }
                            awaitingSnapshot = false;
                            resumeExpected = profile.session;
                            profile.session = GhostBubble.ProfileStore.Decode(
                                GhostBubble.ProfileStore.Encode(profile), profile.owner).session;
                            resumeLives = InitScript.Lifes;
                            sceneHandle = activeScene.handle;
                            deadline = EditorApplication.timeSinceStartup + 30;
                            SceneManager.LoadScene("menu");
                            return;
                        }
                    }
                    goto advance;
                }
                if (level == 1)
                {
                    if (!firstLevelStarted)
                    {
                        if (GamePlay.Instance.GameStatus != GameState.PreTutorial)
                            return;
                        firstLevelStarted = true;
                        Object.FindFirstObjectByType<PreTutorial>().Stop();
                        return;
                    }
                    if (!TryCheckPlayingControls(controller))
                        return;
                }
                else if (level == 2)
                {
                    if (!roundedLevelStarted)
                    {
                        if (GamePlay.Instance.GameStatus != GameState.PreTutorial)
                            return;
                        roundedLevelStarted = true;
                        Object.FindFirstObjectByType<PreTutorial>().Stop();
                        return;
                    }
                    var launcher = controller.boxCatapult.GetComponent<Grid>();
                    if (launcher.Busy == null || !launcher.Busy.GetComponent<ball>().newBall)
                        return;
                }
                else if (GamePlay.Instance.GameStatus != GameState.PreTutorial)
                    return;

                var tiles = Object.FindObjectsByType<ball>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .Where(tile => tile.gameObject.layer == LayerMask.NameToLayer("Ball")).ToArray();
                Require(tiles.Length >= LevelData.map.Count(tile => tile > 0), $"Level {level} has missing board bubbles.");
                Require(tiles.Count(tile => tile.IsStone) == LevelData.map.Count(tile => tile == LevelData.StoneTile), $"Level {level} stone count mismatch.");
                Require(tiles.Count(tile => tile.transform.Find("Wax seal") != null) == LevelData.map.Count(LevelData.IsWaxTile), $"Level {level} wax count mismatch.");
                Require(LevelData.mode == LevelData.ReadMode(level), $"Level {level} target does not match data.");
                Debug.Log($"CAMPAIGN_SMOKE level={level} mode={LevelData.mode} bubbles={tiles.Length}");
                if (level == 2)
                    CheckFullscreenLayout(Camera.main, "game", "Settings", "Scores", "ProgressBar", "Target");
                if (level == 1)
                {
                    Object.FindFirstObjectByType<PreTutorial>().Stop();
                    FindSettings().gameObject.SetActive(false);
                    CheckFullscreenLayout(Camera.main, "game", "Settings", "Scores", "ProgressBar", "Target",
                        "5BallsBoost", "ColorBallBoost", "FireBallBoost", "MenuComplete/Image", "PreTutorial");
                    InitScript.Instance.RestoreLifes();
                    Require(InitScript.Instance.TrySpendLife() && InitScript.Instance.TrySpendLife(),
                        "Could not prepare the life-refund check.");
                    expectedLivesAfterReturning = InitScript.Instance.GetLife() + 1;
                    var list = OpenSettingsAndFindList(FindSettings());
                    waitingForLevelList = true;
                    deadline = EditorApplication.timeSinceStartup + 30;
                    list.onClick.Invoke();
                    list.onClick.Invoke();
                    return;
                }
            }

        advance:
            levelIndex++;
            if (levelIndex == Levels.Length)
            {
                Finish(differences == 0 ? 0 : 1);
                return;
            }
        reload:
            sceneHandle = activeScene.handle;
            deadline = EditorApplication.timeSinceStartup + 30;
            PlayerPrefs.SetInt("OpenLevel", Levels[levelIndex]);
            SceneManager.LoadScene("game");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish(1);
        }
    }

    private static AnimationManager FindSettings()
    {
        return Object.FindObjectsByType<AnimationManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .First(item => item.name == "MenuSettings" && item.gameObject.scene == SceneManager.GetActiveScene());
    }

    private static UnityEngine.UI.Button OpenSettingsAndFindList(AnimationManager menu)
    {
        if (!menu.gameObject.activeSelf)
            menu.ShowSettings(menu.gameObject);
        var list = menu.GetComponentsInChildren<UnityEngine.UI.Button>()
            .First(button => button.name == "LevelList");
        Require(list.onClick.GetPersistentMethodName(0) == nameof(AnimationManager.OpenLevelList),
            "The three-line button is wired to the wrong action.");
        return list;
    }

    private static void CheckPortraitAndMapZoom(MapCamera map)
    {
        CheckFullscreenLayout(map.Camera, "map", "Settings", "Lifes", "Gems", "MenuPlay/Image");
        var zoom = typeof(MapCamera).GetMethod("ZoomAt", BindingFlags.Instance | BindingFlags.NonPublic);
        Vector2 pointer = map.Camera.pixelRect.center;
        float initialSize = map.Camera.orthographicSize;
        zoom.Invoke(map, new object[] { pointer, 0.2f });
        Require(Mathf.Abs(map.Camera.orthographicSize - initialSize * 0.52f) < 0.001f, "Map zoom-in limit is incorrect.");
        zoom.Invoke(map, new object[] { pointer, 8f });
        float expectedMax = Mathf.Min(initialSize * 1.35f, map.Bounds.extents.x / map.Camera.aspect);
        Require(Mathf.Abs(map.Camera.orthographicSize - expectedMax) < 0.001f, "Map zoom-out limit is incorrect.");
        Debug.Log("CAMPAIGN_SMOKE map zoom stays inside the artwork");
    }

    private static void CheckFullscreenLayout(Camera camera, string scene, params string[] controls)
    {
        var viewport = camera.GetComponent("PortraitViewport");
        Require(viewport != null, "Responsive layout was not installed on " + scene);
        var apply = viewport.GetType().GetMethod("ApplyLayout", BindingFlags.Instance | BindingFlags.NonPublic);
        var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
        var profiles = new[]
        {
            (size: new Vector2Int(320, 568), safe: new Rect(0, 0, 320, 568)),
            (size: new Vector2Int(1080, 1920), safe: new Rect(0, 0, 1080, 1920)),
            (size: new Vector2Int(800, 1280), safe: new Rect(0, 0, 800, 1280)),
            (size: new Vector2Int(720, 1280), safe: new Rect(0, 0, 720, 1280)),
            (size: new Vector2Int(720, 1560), safe: new Rect(0, 25, 720, 1480)),
            (size: new Vector2Int(720, 1600), safe: new Rect(0, 24, 720, 1520)),
            (size: new Vector2Int(640, 1493), safe: new Rect(16, 32, 624, 1421)),
            (size: new Vector2Int(768, 1024), safe: new Rect(0, 18, 768, 988))
        };
        bool capture = Environment.GetCommandLineArgs().Contains("-captureFullscreenLayout");
        try
        {
            foreach (var (size, safe) in profiles)
            {
                var target = RenderTexture.GetTemporary(size.x, size.y, 24);
                try
                {
                    camera.targetTexture = target;
                    apply.Invoke(viewport, new object[] { size, safe });
                    Canvas.ForceUpdateCanvases();
                    Require(camera.rect == new Rect(0, 0, 1, 1) &&
                        Mathf.Abs(camera.aspect - (float)size.x / size.y) < 0.001f,
                        $"{scene} does not render fullscreen at {size}.");
                    camera.Render();
                    Canvas.ForceUpdateCanvases();
                    if (scene == "game")
                    {
                        // RenderTexture profiles run in the same frame, so the projected
                        // swap button needs the update it would get on a real resize.
                        var swapProjector = Object.FindFirstObjectByType<Button>();
                        if (swapProjector != null)
                            typeof(Button).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                                .Invoke(swapProjector, null);
                    }
                    var village = canvas.transform.Find("Village/Page");
                    Require(village != null && village.gameObject.activeInHierarchy, $"Missing Village UI {scene}");
                    if(scene=="menu" && AdventureArt.Available)
                    {
                        var gems=village.Find("Wallet/GemBalance").GetComponent<TMPro.TextMeshProUGUI>();
                        Require(gems.text==PlayerPrefs.GetInt("Gems",5).ToString(),"Stale gem balance on cold menu");
                    }
                    var actions = village.GetComponentsInChildren<UnityEngine.UI.Button>();
                    Require(actions.Length >= 3, $"Missing actions in {scene}");
                    foreach (var action in actions)
                    {
                        RequireRectInSafeArea(camera, (RectTransform)action.transform, safe, action.name);
                        Require(action.image && action.image.sprite, "Missing button face: " + action.name);
                    }
                    var overlays = village.GetComponentsInChildren<UnityEngine.UI.Image>()
                        .Where(i => i.name.StartsWith("glyph_")).ToArray();
                    string required = scene == "game" ? "pause" : scene == "map" ? "arrow_right" : "play";
                    Require(overlays.Any(i => i.name.StartsWith("glyph_"+required+"_")), "Missing glyph "+required);
                    Require(overlays.All(i => i.sprite && i.sprite.name == i.name && !i.raycastTarget && i.preserveAspect),
                        "Invalid glyph overlay in "+scene);
                    var texts = village.GetComponentsInChildren<TMPro.TextMeshProUGUI>();
                    Require(texts.Length >= 3 && texts.All(t=>t.font), "Missing TMP text on " + scene);
                    Require(village.GetComponentsInChildren<UnityEngine.UI.Text>().Length == 0, "Legacy Village label");
                    foreach (string control in controls)
                    {
                        var rect = canvas.transform.Find(control) as RectTransform;
                        Require(rect != null, $"Missing UI {scene}/{control}.");
                        if (control == "PreTutorial")
                        {
                            // The banner enters and exits offscreen. Measure it during its visible hold.
                            Vector2 originalPosition = rect.anchoredPosition;
                            rect.GetComponent<Animation>().clip.SampleAnimation(rect.gameObject, 1f);
                            RequireRectInSafeArea(camera, rect, safe, control);
                            rect.anchoredPosition = originalPosition;
                        }
                        else
                        {
                            RequireRectInSafeArea(camera, rect, safe, $"{scene}/{control}");
                        }
                    }

                    if (scene == "game")
                    {
                        CheckGameplayFraming(camera, canvas, safe);
                    }

                    if (capture && (size.y == 568 || size.y == 1024 || size.y == 1600))
                    {
                        string shotName = scene == "game" ? $"game-level-{mainscript.Instance.currentLevel}" : scene;
                        var tutorial = canvas.transform.Find("PreTutorial");
                        var tutorialAnimation = tutorial != null ? tutorial.GetComponent<Animation>() : null;
                        if (tutorialAnimation != null && tutorial.gameObject.activeSelf)
                            CaptureWithoutTutorial(camera, target, tutorialAnimation, $"{shotName}-{size.x}x{size.y}");
                        else
                            CaptureLayout(camera, target, $"{shotName}-{size.x}x{size.y}");
                        if (scene == "game")
                        {
                            if (size.y == 1600)
                                CapturePalette(camera, target, shotName);
                            var settings = FindSettings();
                            try
                            {
                                var list = OpenSettingsAndFindList(settings);
                                Canvas.ForceUpdateCanvases();
                                RequireRectInSafeArea(camera, (RectTransform)list.transform, safe, "Settings List");
                                CaptureLayout(camera, target, $"settings-{size.x}x{size.y}");
                            }
                            finally { settings.gameObject.SetActive(false); }
                        }
                    }
                    Debug.Log($"CAMPAIGN_SMOKE fullscreen {scene} {size.x}x{size.y} safe={safe}");
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.ReleaseTemporary(target);
                }
            }
        }
        finally
        {
            apply.Invoke(viewport, new object[] { new Vector2Int(Screen.width, Screen.height), Screen.safeArea });
            Canvas.ForceUpdateCanvases();
        }
    }

    private static void CheckGameplayFraming(Camera camera, Canvas canvas, Rect safe)
    {
        var game = mainscript.Instance;
        float pixelsPerUnit = camera.pixelHeight / (2f * camera.orthographicSize);
        float diameter = 0.7f * pixelsPerUnit;
        var banner = camera.GetComponentsInChildren<SpriteRenderer>()
            .Single(sprite => sprite.name == "back_for_ui");
        float railY = LevelData.mode == ModeGame.Rounded ? game.topBorder : game.TopBorder.transform.position.y;
        float upperGap = (banner.bounds.min.y - railY) * pixelsPerUnit;
        Require(upperGap >= 0.5f * diameter && upperGap <= diameter, "The gap above the playfield exceeds one bubble.");

        var cover = camera.GetComponentsInChildren<SpriteRenderer>()
            .Where(renderer => renderer.name == "Gameplay backdrop band").Select(renderer => renderer.bounds).ToArray();
        Require(cover.Length == 3 && cover.Min(bounds => bounds.min.y) <= -camera.orthographicSize
            && cover.Max(bounds => bounds.max.y) >= camera.orthographicSize,
            "The gameplay background does not cover the screen.");
        var settings = (RectTransform)canvas.transform.Find("Settings");
        var corners = new Vector3[4];
        settings.GetWorldCorners(corners);
        float settingsTop = camera.WorldToScreenPoint(corners[1]).y;
        float lowerGap = camera.WorldToScreenPoint(new Vector3(0, cover[1].min.y)).y - settingsTop;
        Require(lowerGap >= 0f && lowerGap <= 1.05f * diameter,
            $"The gap above the bottom controls is {lowerGap} px, bubble={diameter} px.");

        Vector3 pivot = game.Balls.parent.position;
        float sweptTop = float.NegativeInfinity;
        foreach (var tile in game.Balls.GetComponentsInChildren<ball>())
        {
            Bounds bounds = tile.GetComponent<SpriteRenderer>().bounds;
            if (LevelData.mode == ModeGame.Rounded)
            {
                float radius = Vector2.Distance(bounds.center, pivot) + Mathf.Max(bounds.extents.x, bounds.extents.y);
                sweptTop = Mathf.Max(sweptTop, pivot.y + radius);
                RequireInSafeArea(camera.WorldToScreenPoint(new Vector3(pivot.x - radius, pivot.y - radius)), safe, "rotating board");
                RequireInSafeArea(camera.WorldToScreenPoint(new Vector3(pivot.x + radius, pivot.y + radius)), safe, "rotating board");
            }
            else
            {
                RequireInSafeArea(camera.WorldToScreenPoint(bounds.min), safe, "board bubble");
                RequireInSafeArea(camera.WorldToScreenPoint(bounds.max), safe, "board bubble");
            }
        }
        if (LevelData.mode == ModeGame.Rounded)
            Require(sweptTop <= railY && railY - sweptTop <= 0.6f, "The rotating board is too far from the upper rail.");
        Vector3 launcher = game.boxCatapult.transform.position;
        RequireInSafeArea(camera.WorldToScreenPoint(launcher), safe, "launcher");
        RequireInSafeArea(camera.WorldToScreenPoint(game.boxSecond.transform.position), safe, "reserve bubble");

        var cups = camera.transform.Find("Cups").GetComponentsInChildren<Pot>();
        Require(cups.Length == 5, "Expected five scoring pots on the playfield.");
        foreach (Pot pot in cups)
        {
            var collider = pot.GetComponent<Collider2D>();
            Require(collider != null && collider.enabled && collider.bounds.center.y < launcher.y,
                "A scoring pot collider is missing or above the launcher.");
            RequireInSafeArea(camera.WorldToScreenPoint(collider.bounds.center), safe, "pot collider");
        }

        Vector2 aimOrigin = (Vector2)launcher + Vector2.up * 1.2f;
        int wallMask = LayerMask.GetMask("Border");
        foreach (float side in new[] { -1f, 1f })
        {
            Vector2 direction = new Vector2(side, 0.25f).normalized;
            string wall = side < 0f ? "LeftBorder" : "RightBorder";
            RaycastHit2D[] hits = Physics2D.RaycastAll(aimOrigin, direction, 12f, wallMask);
            RaycastHit2D hit = hits.FirstOrDefault(item => item.collider.name == wall);
            Require(hit.collider != null && Vector2.Reflect(direction, hit.normal).x * side < 0f,
                $"The aim ray does not reflect inward at {wall}.");
        }
    }

    // Presentation-only fixture. Restore the original five renderers before continuing the shot tests.
    private static void CapturePalette(Camera camera, RenderTexture target, string name)
    {
        var renderers = mainscript.Instance.Balls.GetComponentsInChildren<ColorBallScript>()
            .Where(c => (int)c.mainColor >= 1 && (int)c.mainColor <= 5)
            .Select(c => c.GetComponent<SpriteRenderer>()).Where(r => r.enabled).Take(5).ToArray();
        Require(renderers.Length == 5, "Insufficient palette samples");
        var originals = renderers.Select(r => r.sprite).ToArray();
        var radii = renderers.Select(r => r.GetComponent<CircleCollider2D>().radius).ToArray();
        try
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                var art = VillageArt.Bubble((BallColor)(i+1));
                Require(art != null, "Missing color " + (i+1));
                renderers[i].sprite = art;
                Require(renderers[i].GetComponent<CircleCollider2D>().radius == radii[i], "Palette changed radius");
            }
            CaptureLayout(camera, target, name + "-palette");
        }
        finally
        {
            for (int i = 0; i < renderers.Length; i++) renderers[i].sprite = originals[i];
        }
    }

    private static void CaptureWithoutTutorial(Camera camera, RenderTexture target, Animation animation, string name)
    {
        var rect = (RectTransform)animation.transform;
        Vector2 position = rect.anchoredPosition;
        rect.anchoredPosition -= Vector2.up * 4000;
        try { CaptureLayout(camera, target, name); }
        finally { rect.anchoredPosition = position; }
    }

    private static void RequireRectInSafeArea(Camera camera, RectTransform rect, Rect safe, string name)
    {
        rect.ForceUpdateRectTransforms();
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        foreach (Vector3 corner in corners)
            RequireInSafeArea(camera.WorldToScreenPoint(corner), safe, name);
    }

    private static void RequireInSafeArea(Vector2 point, Rect safe, string control)
    {
        const float tolerance = 1f;
        Require(point.x >= safe.xMin - tolerance && point.x <= safe.xMax + tolerance
            && point.y >= safe.yMin - tolerance && point.y <= safe.yMax + tolerance,
            $"{control} has a point outside the safe area: {point}, safe={safe}.");
    }

    private static void CaptureLayout(Camera camera, RenderTexture target, string name)
    {
        var previous = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            System.IO.File.WriteAllBytes($"Logs/responsive-{name}.png", image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.Destroy(image);
        }
    }

    private static bool TryCheckPlayingControls(mainscript controller)
    {
        var launcher = controller.boxCatapult.GetComponent<Grid>();
        var reserve = controller.boxSecond.GetComponent<Grid>();
        if (launcher.Busy == null || reserve.Busy == null || launcher.Busy == reserve.Busy
            || !launcher.Busy.GetComponent<ball>().newBall)
            return false;

        var swap = GameObject.Find("Swap reserve bubble").GetComponent<UnityEngine.UI.Button>();
        Canvas.ForceUpdateCanvases();
        var input = new PointerEventData(EventSystem.current) { position = Camera.main.WorldToScreenPoint(reserve.transform.position) };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(input, hits);
        Require(hits.Any(hit => hit.gameObject == swap.gameObject), "The spare bubble is outside the swap touch target.");
        Require(Camera.main.WorldToViewportPoint(new Vector3(-4f, 6f, 0f)).x > 0f
            && Camera.main.WorldToViewportPoint(new Vector3(4f, 6f, 0f)).x < 1f,
            "The gameplay viewport clips the outer bubble columns.");
        var first = launcher.Busy;
        var second = reserve.Busy;
        swap.onClick.Invoke();
        Require(launcher.Busy == second && reserve.Busy == first, "The visible swap button did not swap the bubbles.");

        var menu = FindSettings();
        menu.ShowSettings(menu.gameObject);
        foreach (string key in new[] { "Music", "Sound" })
        {
            var toggle = menu.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(item => item.name == key + "Off");
            int original = PlayerPrefs.GetInt(key, 1);
            toggle.onClick.Invoke();
            Require(PlayerPrefs.GetInt(key) == 1 - original, $"{key} did not toggle through the settings menu.");
            toggle.onClick.Invoke();
        }
        menu.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(item => item.name == "Info").onClick.Invoke();
        Require(GamePlay.Instance.GameStatus == GameState.PreTutorial
            && Object.FindFirstObjectByType<PreTutorial>() != null, "The info button did not show gameplay help.");
        Debug.Log("CAMPAIGN_SMOKE reserve swap and settings callbacks");
        return true;
    }

    static bool awaitingSnapshot;
    static GhostBubble.Checkpoint resumeExpected;
    static int resumeLives;

    static bool VerifyResume(mainscript game)
    {
        if (GamePlay.Instance.GameStatus != GameState.Playing || game.creatorBall.Moving) return false;
        var first = game.boxCatapult.GetComponent<Grid>().Busy;
        var second = game.boxSecond.GetComponent<Grid>().Busy;
        if (first == null || second == null || !first.GetComponent<ball>().newBall) return false;
        var expected = resumeExpected;
        var board = game.creatorBall.Board;
        Require(InitScript.Lifes == resumeLives, "resume changed lives");
        Require(game.Session.Sequence == expected.sequence && game.Session.Phase == ShotPhase.Ready &&
            LevelData.LimitAmount == expected.shots && mainscript.Score == expected.score &&
            game.ComboCount == expected.combo && game.TargetCounter1 == expected.targets, "resume changed gameplay");
        Require(LevelData.ShotDraws == expected.cursor && LevelData.AttemptSeed == expected.seed &&
            game.creatorBall.OpeningIndex == expected.opening &&
            (int)first.GetComponent<ColorBallScript>().mainColor == expected.primary &&
            (int)second.GetComponent<ColorBallScript>().mainColor == expected.reserve, "resume changed shots");
        Require(board.Stage.Save().SequenceEqual(expected.stage) && game.Specials.Save() == expected.effects,
            "resume changed objectives or inventory");
        Require(Mathf.Abs(Mathf.DeltaAngle(game.Balls.parent.eulerAngles.z, expected.rotation)) < .01f,
            "resume changed rotation");
        for (int i = 0; i < board.Model.Count; i++)
        {
            Require(expected.cells[i] == board.Model[i], $"resume changed cell {i}");
            if (i >= BoardEngine.Width || expected.cells[i] == 0) continue;
            var bubble = game.creatorBall.squares[i].GetComponent<Grid>().Busy.GetComponent<ball>();
            Require(bubble.isTarget == ((expected.targetMask & (1 << i)) != 0), $"resume changed target {i}");
        }
        Debug.Log($"RESUME_CHECK mode={LevelData.mode} level={expected.level} sequence={expected.sequence} board={board.Model.Fingerprint():X8}");
        resumeExpected = null;
        return true;
    }

    // Compare the first divergent transition, never feed a mismatched board into the next turn.
    static readonly bool PhysicsReplay = Environment.GetCommandLineArgs().Contains("-physicsReplay");
    static readonly bool VerifyForecast = Environment.GetCommandLineArgs().Contains("-verifyForecast");
    static bool SettledReplay => PhysicsReplay || VerifyForecast;
    static GhostBubble.Campaign.CampaignSolver solver;
    static string forecast;
    static string[] predictions;
    static string Output(int id) => $"Builds/PhysicsReplay/{id:D3}-effective-1729.csv";
    static string[] trace;
    static int turn, differences;
    static bool inFlight, swapped;
    static bool Replay(mainscript game)
    {
        if (GamePlay.Instance.GameStatus == GameState.PreTutorial)
        {
            Object.FindFirstObjectByType<PreTutorial>().Stop();
            return false;
        }
        int id = game.currentLevel;
        string hash = game.creatorBall.Board.Model.Fingerprint().ToString("X8");
        if (trace == null)
        {
            Require(LevelData.AttemptSeed == 1729, "Run with -campaignSeed 1729");
            string folder = SettledReplay ? "Tools/Campaign/ReplayInputs" : "Builds/CampaignAudit";
            trace = System.IO.File.ReadAllLines($"{folder}/{id:D3}-effective-1729.csv");
            if (SettledReplay)
            {
                Require(!(PhysicsReplay && VerifyForecast), "Choose prediction or independent verification");
                Time.timeScale = 5;
                if (VerifyForecast)
                {
                    predictions = System.IO.File.ReadAllLines(Output(id));
                    Require(predictions.Length == trace.Length, "Incomplete forecast");
                    for (int i=0;i<trace.Length;i++)
                        Require(predictions[i].Split(',').Take(2).SequenceEqual(trace[i].Split(',').Take(2)), "Changed shot input");
                }
            }
            Require(trace.Length > 0, "Empty trace");
            if (PhysicsReplay)
            {
                var draft = GhostBubble.Campaign.CampaignAudit.Load(id);
                draft.Link(id,GhostBubble.Campaign.CampaignAudit.Resources+"/LegacyLinks.txt");
                solver = new GhostBubble.Campaign.CampaignSolver(draft,1729);
                System.IO.Directory.CreateDirectory("Builds/PhysicsReplay");
            }
        }
        string[] row = (PhysicsReplay && inFlight ? forecast : VerifyForecast ? predictions[turn] : trace[turn]).Split(',');
        bool End(string reason)
        {
            if (reason != "equal") differences++;
            Debug.Log($"UNITY_PARITY level={id} turn={turn+1} result={reason} expected={string.Join(",",row)} hash={hash} cell={game.LastAttachment} phase={game.Session.Phase}");
            if (SettledReplay) Time.timeScale = 1;
            trace = null;
            turn = 0;
            inFlight = swapped = false;
            return true;
        }
        if (inFlight)
        {
            if (game.Session.Phase is ShotPhase.Shooting or ShotPhase.Attach) return false;
            if (game.LastAttachment != int.Parse(row[3]) || hash != row[6] ||
                game.Session.Phase.ToString() != row[8]) return End("resolution");
            if (SettledReplay && (game.ReplayWallContacts != int.Parse(row[4]) ||
                game.Session.Sequence != turn+1)) return End("bank-or-turn");
            if (turn+1 == trace.Length)
            {
                if (PhysicsReplay) System.IO.File.WriteAllLines(Output(id),solver.Trace);
                return End("equal");
            }
            if (game.Session.Phase != ShotPhase.Ready) return End("early-terminal");
            turn++;
            inFlight = swapped = false;
            deadline = EditorApplication.timeSinceStartup + 30;
            return false;
        }
        var launcher = game.boxCatapult.GetComponent<Grid>();
        if (GamePlay.Instance.GameStatus != GameState.Playing || game.creatorBall.Moving ||
            Grid.waitForAnim || mainscript.StopControl || !launcher.Busy || !launcher.Busy.GetComponent<ball>().newBall ||
            !game.boxSecond.GetComponent<Grid>().Busy) return false;
        if (PhysicsReplay)
        {
            row[5] = solver.Board.Fingerprint().ToString("X8");
            row[2] = (row[1]=="1"?solver.Reserve:solver.Current).ToString();
        }
        if (hash != row[5]) return End("board");
        if (row[1] == "1" && !swapped)
        {
            var previous = launcher.Busy;
            GameObject.Find("Swap reserve bubble").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            swapped = previous != launcher.Busy;
            return false;
        }
        var loaded = launcher.Busy;
        // A new launcher's spawn clip scales both collision shapes. Compare settled shots.
        if (SettledReplay && loaded.GetComponent<Animation>().isPlaying) return false;
        if ((int)loaded.GetComponent<ColorBallScript>().mainColor != int.Parse(row[2])) return End("color");
        float angle = int.Parse(row[0])*Mathf.Deg2Rad;
        Vector2 aim = (Vector2)loaded.transform.position + 8*new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
        Physics2D.SyncTransforms();
        Vector2 origin = loaded.transform.position;
        DrawLine.Predict(loaded,(aim-origin).normalized);
        var squares = game.creatorBall.squares;
        var board = game.creatorBall.Board.Model;
        int bottom = Enumerable.Range(0,board.Count).Last(i => board[i]!=0);
        var cell = squares[bottom].GetComponent<Grid>().Busy;
        Debug.Log($"TRACE_GEOMETRY level={id} turn={turn+1} origin={origin:F4} zero={squares[0].transform.position:F4} bottom={bottom}@{cell.transform.position:F4} radii={loaded.GetComponent<CircleCollider2D>().radius*loaded.transform.lossyScale.x:F4}+{cell.GetComponent<CircleCollider2D>().radius*cell.transform.lossyScale.x:F4} path={DrawLine.waypoints[1]:F4}/{DrawLine.waypoints[2]:F4}");
        if (SettledReplay && LevelData.mode == ModeGame.Vertical)
            Require(!DrawLine.Reflects(game.TopBorder.GetComponent<Collider2D>()), "Vertical ceiling reflected");
        if (PhysicsReplay)
        {
            var prediction = GhostBubble.Campaign.ShotProbe.Predict(game,loaded,aim);
            if (prediction.cell<0) return End("no-contact");
            forecast = solver.PredictTurn(int.Parse(row[0]),swapped,prediction.cell,prediction.banks);
            Debug.Log($"FORECAST level={id} turn={turn+1} {forecast}");
        }
        Require(game.Session.Aim() && loaded.GetComponent<ball>().TryLaunch(aim), "Replay launch");
        inFlight = true;
        return false;
    }

    static IEnumerable<(SpecialKind first, SpecialKind second)> Cases()
    {
        for (int i=1; i<=6; i++)
        {
            yield return ((SpecialKind)i, SpecialKind.None);
            for (int j=i; j<=6; j++) yield return ((SpecialKind)i,(SpecialKind)j);
        }
    }

    static float castAt;
    static bool pulse;
    static bool CheckCast(mainscript game)
    {
        var (first,second) = Cases().ElementAt(levelIndex);
        if (GamePlay.Instance.GameStatus == GameState.PreTutorial)
        {
            Object.FindFirstObjectByType<PreTutorial>().Stop();
            return false;
        }
        if (launchedIndex != levelIndex)
        {
            var loaded = game.boxCatapult.GetComponent<Grid>().Busy;
            if (GamePlay.Instance.GameStatus != GameState.Playing || !loaded || game.creatorBall.Moving ||
                !loaded.GetComponent<ball>().newBall || Grid.waitForAnim || mainscript.StopControl) return false;
            PlayerPrefs.SetInt("ReducedMotion",0);
            PlayerPrefs.SetInt("Sound",1);
            game.Specials.Restore(0);
            Require(game.Specials.Grant(first), "First grant");
            if (second != SpecialKind.None)
            {
                Require(game.Specials.Grant(second), "Second grant");
                game.ToggleSpecial(0);
            }
            int target = Array.FindLastIndex(LevelData.map, tile => LevelData.IsWaxTile(tile) || tile == 20);
            Require(target >= 0, "No obstacle");
            initialShots = LevelData.LimitAmount;
            initialBoard = game.creatorBall.Board.Model.Fingerprint();
            Require(game.Session.Aim() && loaded.GetComponent<ball>().TryLaunch(game.creatorBall.squares[target].transform.position),
                "Cast launch");
            launchedIndex = levelIndex;
            castAt = -1;
            pulse = false;
            return false;
        }
        if (game.Session.Phase is ShotPhase.Shooting or ShotPhase.Attach) return false;
        if (castAt < 0) castAt = Time.time;
        var trails = game.GetComponentsInChildren<LineRenderer>();
        if(AdventureArt.Available && AdventureFx.ActiveCastParticles>0 && !pulse)
        {
            pulse=true;
            Debug.Log($"ART_CAST {first}+{second} active={AdventureFx.ActiveCastParticles}");
        }
        if(!AdventureArt.Available) pulse |= trails.Any(t => t.name == "Special trail" && t.loop && t.widthMultiplier > 0);
        if (Time.time - castAt < .8f) return false;
        Require(AdventureFx.ActiveCastParticles==0,"Cast pool did not drain "+first+"+"+second);
        Require(pulse && !trails.Any(t=>t.name=="Special trail"), "Pulse or cleanup "+first+"+"+second);
        Require(game.Session.Sequence == 1 && LevelData.LimitAmount == initialShots-1 &&
            game.LastAttachment >= 0 && game.creatorBall.Board.Model.Fingerprint()!=initialBoard &&
            game.Specials.LastFirst == first && game.Specials.LastSecond == second &&
            !game.Specials.Pending && game.Specials.Save()==0, "Cast resolution "+first+"+"+second);
        Debug.Log($"UNITY_CAST level={game.currentLevel} pair={first}+{second} target={game.LastAttachment} pulse=clean");
        return true;
    }

    static int launchedIndex = -1;
    static Quaternion rotation;
    static Vector2 predicted;
    static uint initialBoard;
    static float initialShots;
    static bool ExerciseShot(mainscript game)
    {
        var session = game.Session;
        bool rounded = levelIndex == 8;
        bool bank = levelIndex == 11;
        bool falling = levelIndex == 12;
        bool legacy = levelIndex == 13;
        bool special = levelIndex == 16 || levelIndex == 17;
        bool obstacle = levelIndex == 14 || levelIndex == 15;
        bool final = levelIndex == 9 || levelIndex == 10;
        bool win = levelIndex == 10;
        if (launchedIndex != levelIndex)
        {
            if (GamePlay.Instance.GameStatus == GameState.PreTutorial)
            {
                Object.FindFirstObjectByType<PreTutorial>().Stop();
                return false;
            }
            var loaded = game.boxCatapult.GetComponent<Grid>().Busy;
            if (GamePlay.Instance.GameStatus != GameState.Playing || loaded == null ||
                !loaded.GetComponent<ball>().newBall || game.creatorBall.Moving) return false;
            var bubble = loaded.GetComponent<ball>();
            Require(session.Sequence == 0 && session.Phase == ShotPhase.Ready, "retry retained session");
            var settings = FindSettings();
            settings.ShowSettings(settings.gameObject);
            Require(Time.timeScale == 0 && GamePlay.Instance.GameStatus == GameState.Pause, "settings pause");
            settings.ShowSettings(settings.gameObject);
            Require(Time.timeScale > 0 && GamePlay.Instance.GameStatus == GameState.Playing, "settings resume");
            Require(session.Aim() && !bubble.TryLaunch(loaded.transform.position), "launcher dead zone");
            if (final) LevelData.LimitAmount = 1;
            if (win) game.TargetCounter1 = 5;
            if (levelIndex == 9) loaded.GetComponent<ColorBallScript>().SetColor(BallColor.yellow);
            rotation = game.Balls.parent.rotation;
            initialShots = LevelData.LimitAmount;
            initialBoard = game.creatorBall.Board.Model.Fingerprint();
            Vector2 aim = game.creatorBall.squares[rounded ? 146 : 37].transform.position;
            if (bank) aim = (Vector2)loaded.transform.position + new Vector2(6f, 5f);
            if (bank)
            {
                Physics2D.SyncTransforms();
                DrawLine.Predict(loaded, (aim - (Vector2)loaded.transform.position).normalized);
                predicted = DrawLine.waypoints[2];
                Debug.Log($"BANK origin={DrawLine.waypoints[0]} wall={DrawLine.waypoints[1]} expected={predicted}");
                Require(DrawLine.waypoints[1].x > 3 && predicted.x < 0, "preview did not cross center");
            }
            if (special) bubble.SetBoost(levelIndex == 16 ? BoostType.ColorBallBoost : BoostType.FireBallBoost);
            if (obstacle)
            {
                int target = Array.FindLastIndex(LevelData.map, tile => LevelData.IsWaxTile(tile) || tile == 20);
                Require(target >= 0, "missing obstacle");
                aim = game.creatorBall.squares[target].transform.position;
            }
            if (legacy) aim = game.creatorBall.squares[324].transform.position;
            if (falling)
            {
                // Isolate an existing lower tile by cutting all six edges.
                foreach (int id in game.creatorBall.Board.Model.Neighbors(34))
                {
                    var neighbor = game.creatorBall.squares[id].GetComponent<Grid>().Busy;
                    if (neighbor != null) neighbor.GetComponent<ball>().StartFall();
                }
                Require(game.creatorBall.Board.Model[34] != 0, "missing fall fixture");
            }
            Require(game.creatorBall.Board.Nearest(new Vector2(1000,1000), 0) == -1, "no legal cell");
            Require(bubble.TryLaunch(aim) && !bubble.TryLaunch(aim), "launch guard");
            launchedIndex = levelIndex;
            return false;
        }
        if (session.Phase == ShotPhase.Shooting || session.Phase == ShotPhase.Attach) return false;
        Require(session.Sequence == 1 && LevelData.LimitAmount == initialShots - 1, "shot count");
        if (special) Require(game.LastAttachment == -1 && mainscript.Score > 0, "boost did not resolve");
        else Require(game.LastAttachment >= 0, "missed board");
        if (bank)
        {
            Vector2 snapped = game.creatorBall.squares[game.LastAttachment].transform.position;
            Require(game.LastAttachment % 11 < 6 && Vector2.Distance(predicted, snapped) < 0.67f,
                $"incorrect rebound {game.LastAttachment} expected={predicted} snapped={snapped}");
        }
        if (falling)
        {
            Require(game.creatorBall.Board.Model[34] == 0, "detached cell remained");
            Require(mainscript.Score == 575, "logical drop score");
        }
        if (legacy) Require(game.LastAttachment / 11 >= 28, "incorrect long board contact");
        Require(game.creatorBall.Board.Model.Fingerprint() != initialBoard, "no attachment");
        Require(session.Phase == (win ? ShotPhase.Win : final ? ShotPhase.Lose : ShotPhase.Ready),
            $"wrong phase {session.Phase} targets={game.TargetCounter1}");
        if (rounded && rotation == game.Balls.parent.rotation) return false;
        if (levelIndex == 7 || win) Require(mainscript.Score == 450 && game.LastAttachment == 49, "vertical replay");
        if (rounded) Require(mainscript.Score == 210 && game.LastAttachment == 158, "rounded replay");
        Debug.Log($"SHOT_CHECK case={levelIndex} mode={LevelData.mode} phase={session.Phase} score={mainscript.Score}");
        return true;
    }

    private static void OnRuntimeLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Finish(1);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Finish(int result)
    {
        if (stopping)
            return;
        stopping = true;
        SessionState.SetInt(SessionKey + "Exit", result);
        Application.logMessageReceived -= OnRuntimeLog;
        EditorApplication.update -= CheckScene;
        EditorApplication.ExitPlaymode();
    }

    private static void RestoreAndQuit()
    {
        var snapshot = JsonUtility.FromJson<Preferences>(SessionState.GetString(SessionKey, ""));
        for (int index = 0; index < IntegerPreferences.Length; index++)
        {
            if (snapshot.Exists[index])
                PlayerPrefs.SetInt(IntegerPreferences[index], snapshot.Values[index]);
            else
                PlayerPrefs.DeleteKey(IntegerPreferences[index]);
        }
        if (snapshot.HasDeadline)
            PlayerPrefs.SetString("NextLifeUtc", snapshot.Deadline);
        else
            PlayerPrefs.DeleteKey("NextLifeUtc");
        PlayerPrefs.Save();
        SessionState.EraseString(SessionKey);
        int result = SessionState.GetInt(SessionKey + "Exit", 1);
        Debug.Log($"CAMPAIGN_SMOKE result={result}");
        EditorApplication.Exit(result);
    }
}

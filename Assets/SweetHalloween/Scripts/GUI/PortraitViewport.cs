using System.Collections.Generic;
using Assets.Plugins.SmartLevelsMap.Scripts;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
internal sealed class PortraitViewport : MonoBehaviour
{
    private const float DesignWidth = 800f;
    private const float DesignHeight = 1280f;
    private const float UiMargin = 12f;
    private const float HudHeight = 84f;
    private const float ControlsHeight = 120f;
    private const float BubbleDiameter = 0.7f;
    private const float Gap = BubbleDiameter * 0.7f;
    private mainscript game;
    private Transform board;
    private Transform[] lowerObjects;
    private Grid launcher;
    private Grid reserve;
    private float initialTop;
    private float boardOffset;
    private float launcherOffset;
    private readonly List<SpriteRenderer> backdropExtensions = new();

    private Camera gameCamera;
    private Canvas canvas;
    private MapCamera map;
    private SpriteRenderer backdrop;
    private SpriteRenderer hud;
    private bool gameplay;
    private Transform menuLogoGroup;
    private Vector3 logoPosition;
    private Vector2Int previousScreenSize;
    private Rect previousSafeArea;
    private Bounds originalBackdrop;
    private Vector3 backdropScale;
    private float mapDesignZoom;
    private readonly List<(RectTransform rect, Vector2 min, Vector2 max)> anchors = new();
    private readonly List<SpriteRenderer> backdropBands = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    private static void Install(Scene scene, LoadSceneMode mode)
    {
        if ((scene.name == "game" || scene.name == "menu" || scene.name == "map")
            && Camera.main != null && !Camera.main.TryGetComponent<PortraitViewport>(out _))
        {
            Camera.main.gameObject.AddComponent<PortraitViewport>();
        }
    }

    private void Awake()
    {
        gameCamera = GetComponent<Camera>();
        map = GetComponent<MapCamera>();
        mapDesignZoom = gameCamera.orthographicSize;
        canvas = GameObject.Find("Canvas")?.GetComponent<Canvas>();
        backdrop = GameObject.Find("Background")?.GetComponent<SpriteRenderer>();
        gameplay = gameObject.scene.name == "game";
        if (gameplay)
        {
            CacheGameplayObjects();
            foreach (Transform child in transform)
            {
                if (child.name == "back_for_ui" && child.gameObject.activeSelf
                    && child.TryGetComponent(out hud) && hud.sprite != null)
                    break;
                hud = null;
            }
        }

        if (map != null)
            FitMapBoundsToArtwork();
        if (backdrop != null)
        {
            originalBackdrop = backdrop.bounds;
            backdropScale = backdrop.transform.localScale;
            if (gameplay && backdrop.sprite != null)
                SplitGameplayBackdrop();
        }

        if (canvas != null)
        {
            if (canvas.TryGetComponent(out CanvasScaler scaler))
                scaler.enabled = false;

            // Preserve the hierarchy used by the game's menu and popup callbacks.
            foreach (Transform child in canvas.transform)
            {
                if (child is RectTransform rect)
                {
                    anchors.Add((rect, rect.anchorMin, rect.anchorMax));
                    if (rect.name == "Settings" || rect.name == "MenuSettings")
                    {
                        rect.anchoredPosition += new Vector2(40f, 40f);
                        if (rect.name == "Settings")
                            rect.sizeDelta = new Vector2(128f, 128f);
                    }
                    else if (gameplay && (rect.name == "5BallsBoost" || rect.name == "ColorBallBoost"
                        || rect.name == "FireBallBoost"))
                    {
                        if (rect.TryGetComponent(out Graphic graphic))
                        {
                            Vector2 padding = (new Vector2(124f, 124f) - rect.sizeDelta) * 0.5f;
                            graphic.raycastPadding = new Vector4(-padding.x, -padding.y, -padding.x, -padding.y);
                        }
                    }
                    else if (map != null && rect.name == "Gems")
                        rect.anchoredPosition -= new Vector2(92f, 0f);
                }
                else if (child.Find("Logo") != null)
                {
                    menuLogoGroup = child;
                    logoPosition = child.localPosition;
                }
            }
        }

        Update();
    }

    private void Update()
    {
        var size = new Vector2Int(Screen.width, Screen.height);
        Rect safeArea = Screen.safeArea;
        if (size.x <= 0 || size.y <= 0 || (size == previousScreenSize && safeArea == previousSafeArea))
            return;

        if (gameplay && previousScreenSize.x > 0 && !CanMoveGameplay())
            return;
        previousScreenSize = size;
        previousSafeArea = safeArea;
        ApplyLayout(size, safeArea);
    }

    private void ApplyLayout(Vector2Int size, Rect safeArea)
    {
        Rect screen = new Rect(0, 0, size.x, size.y);
        safeArea = ClampSafeArea(screen, safeArea);
        float scale = UiScale(safeArea);
        var uiSize = new Vector2(DesignWidth * scale, safeArea.height - 2f * UiMargin * scale);
        Rect ui = new Rect(safeArea.center - uiSize * 0.5f, uiSize);

        gameCamera.rect = new Rect(0, 0, 1, 1);
        gameCamera.aspect = screen.width / screen.height;
        if (map != null)
        {
            // Keep enough of the route visible on narrow phones. The edges of the map art
            // bound zoom-out so it never exposes empty space beside the route.
            float maxZoom = map.Bounds.extents.x / gameCamera.aspect;
            float defaultZoom = Mathf.Min(maxZoom, Mathf.Max(mapDesignZoom, 3.5f * screen.height / safeArea.width));
            map.SetViewportZoomRange(defaultZoom, maxZoom);
        }
        else if (gameplay)
        {
            gameCamera.orthographicSize = GameplayHalfHeight(screen, safeArea);
            float unitsPerPixel = 2f * gameCamera.orthographicSize / screen.height;
            float width = screen.width * unitsPerPixel;
            float hudBottom = (ui.yMax - HudHeight * scale - screen.center.y) * unitsPerPixel;
            LayoutGameplay(hudBottom, (ui.yMin + ControlsHeight * scale - screen.center.y) * unitsPerPixel);
            if (hud != null)
                SetSpriteRect(hud, -width * 0.5f, width * 0.5f, hudBottom, gameCamera.orthographicSize);
            if (backdropBands.Count > 0)
                LayoutGameplayBackdrop(width);
        }
        else if (backdrop != null)
        {
            float width = 2f * gameCamera.orthographicSize * gameCamera.aspect;
            float cover = Mathf.Max(width / originalBackdrop.size.x,
                2f * gameCamera.orthographicSize / originalBackdrop.size.y);
            backdrop.transform.localScale = backdropScale * cover;
        }

        if (canvas == null)
            return;

        canvas.scaleFactor = scale;
        canvas.GetComponent<VillageScreen>()?.Layout(safeArea, screen.size);
        foreach (var (rect, min, max) in anchors)
        {
            rect.anchorMin = ToScreenAnchor(ui, screen.size, min);
            rect.anchorMax = ToScreenAnchor(ui, screen.size, max);
        }

        if (menuLogoGroup != null)
            menuLogoGroup.localPosition = logoPosition + (Vector3)((ui.center - screen.center) / scale);
    }

    private void CacheGameplayObjects()
    {
        game = GetComponent<mainscript>();
        board = game.Balls.parent;
        launcher = game.boxCatapult.GetComponent<Grid>();
        reserve = game.boxSecond.GetComponent<Grid>();
        bool rounded = LevelData.ReadMode(game.currentLevel) == ModeGame.Rounded;
        // Vertical boards start at the painted rail, while rounded boards use the
        // existing upper bounce limit, leaving room for the rotating cluster.
        initialTop = rounded ? game.topBorder : game.TopBorder.transform.position.y;
        lowerObjects = new[]
        {
            launcher.transform, reserve.transform, transform.Find("Cups"),
            transform.Find("BottomBorder"), game.GameOverBorderObject.transform,
            transform.Find("borderForRoundedLevels"), GameObject.Find("CanvasPots").transform,
            GameObject.Find("CanvasMoves").transform, game.FireEffect.transform,
            FindFirstObjectByType<CharAnim>()?.transform
        };
    }

    private bool CanMoveGameplay()
    {
        return GamePlay.Instance != null && GamePlay.Instance.GameStatus == GameState.Playing
            && !mainscript.StopControl && !Grid.waitForAnim && game.checkBall == null
            && iTween.Count(board.gameObject) == 0
            && game.newBall2 == null && launcher.Busy != null && reserve.Busy != null
            && launcher.Busy.GetComponent<ball>().newBall
            && !launcher.Busy.GetComponent<ball>().setTarget;
    }

    private void LayoutGameplay(float hudBottom, float controlsTop)
    {
        float newBoardOffset = hudBottom - Gap - initialTop;
        float newLauncherOffset = controlsTop + Gap - (originalBackdrop.min.y + originalBackdrop.size.y * 0.088f);
        float boardDelta = newBoardOffset - boardOffset;
        float launcherDelta = newLauncherOffset - launcherOffset;
        if (Mathf.Approximately(boardDelta, 0f) && Mathf.Approximately(launcherDelta, 0f))
            return;

        DrawLine.CancelAim();
        board.position += Vector3.up * boardDelta;
        Transform rail = game.TopBorder.transform;
        if (!rail.IsChildOf(board))
            rail.position += Vector3.up * boardDelta;

        foreach (Transform item in lowerObjects)
        {
            if (item != null)
                item.position += Vector3.up * launcherDelta;
        }
        if (creatorBall.Instance != null && creatorBall.Instance.gameObject.scene == gameObject.scene)
            creatorBall.Instance.MoveOpeningStars(boardDelta);
        if (launcher.Busy != null)
            launcher.Busy.transform.position += Vector3.up * launcherDelta;
        if (reserve.Busy != null && reserve.Busy != launcher.Busy)
            reserve.Busy.transform.position += Vector3.up * launcherDelta;

        game.BottomLayoutOffset = newLauncherOffset;
        game.BoardLayoutOffset = newBoardOffset;
        game.bottomBorder += launcherDelta;
        game.gameOverBorder += launcherDelta;
        game.topBorder += boardDelta;
        boardOffset = newBoardOffset;
        launcherOffset = newLauncherOffset;
        Physics2D.SyncTransforms();
    }

    private void FitMapBoundsToArtwork()
    {
        Bounds artwork = default;
        bool found = false;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            if (!root.name.StartsWith("map_0") || !root.TryGetComponent(out SpriteRenderer tile) || tile.sprite == null)
                continue;
            if (found)
                artwork.Encapsulate(tile.bounds);
            else
                artwork = tile.bounds;
            found = true;
        }

        if (!found)
            return;

        Bounds bounds = map.Bounds;
        bounds.SetMinMax(new Vector3(bounds.min.x, artwork.min.y, bounds.min.z),
            new Vector3(bounds.max.x, artwork.max.y, bounds.max.z));
        map.Bounds = bounds;
    }

    private static Rect ClampSafeArea(Rect screen, Rect safeArea)
    {
        Rect clipped = Rect.MinMaxRect(Mathf.Max(screen.xMin, safeArea.xMin), Mathf.Max(screen.yMin, safeArea.yMin),
            Mathf.Min(screen.xMax, safeArea.xMax), Mathf.Min(screen.yMax, safeArea.yMax));
        return clipped.width > 0f && clipped.height > 0f ? clipped : screen;
    }

    private static float UiScale(Rect safeArea)
    {
        return Mathf.Min(safeArea.width / (DesignWidth + 2f * UiMargin),
            safeArea.height / (DesignHeight + 2f * UiMargin));
    }

    private static float GameplayHalfHeight(Rect screen, Rect safeArea)
    {
        float scale = UiScale(safeArea);
        float halfWidth = Mathf.Min(screen.center.x - safeArea.xMin, safeArea.xMax - screen.center.x);
        float playHeight = safeArea.height - (HudHeight + ControlsHeight + 2f * UiMargin) * scale;
        float boardWidth = Mathf.Min(2f * (halfWidth - UiMargin * scale), 0.75f * safeArea.height);
        float unitsPerPixel = Mathf.Max(8.9f / Mathf.Max(1f, boardWidth), 12.85f / Mathf.Max(1f, playHeight));
        return unitsPerPixel * screen.height * 0.5f;
    }

    private static Vector2 ToScreenAnchor(Rect area, Vector2 screen, Vector2 anchor)
    {
        return (area.min + Vector2.Scale(area.size, anchor)) / screen;
    }

    private void SplitGameplayBackdrop()
    {
        // The pumpkin and score pots are baked into the artwork. Keep that band
        // registered to the world-space launcher, colliders and scores.
        Sprite source = backdrop.sprite;
        Rect texture = source.rect;
        int[] rows = { 0, Mathf.RoundToInt(texture.height * 0.088f),
            Mathf.RoundToInt(texture.height * 0.263f), (int)texture.height };
        for (int i = 0; i < rows.Length - 1; i++)
        {
            float y = texture.y + rows[i];
            float height = rows[i + 1] - rows[i];
            backdropBands.Add(CreateBackdropSprite(source, new Rect(texture.x, y, texture.width, height),
                "Gameplay backdrop band"));
            backdropExtensions.Add(CreateBackdropSprite(source, new Rect(texture.x, y, 1, height),
                "Gameplay backdrop extension"));
            backdropExtensions.Add(CreateBackdropSprite(source, new Rect(texture.xMax - 1, y, 1, height),
                "Gameplay backdrop extension"));
        }
        backdrop.enabled = false;
    }

    private SpriteRenderer CreateBackdropSprite(Sprite source, Rect rect, string name)
    {
        var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform, false);
        renderer.transform.localPosition = backdrop.transform.localPosition;
        renderer.sharedMaterial = backdrop.sharedMaterial;
        renderer.sortingLayerID = backdrop.sortingLayerID;
        renderer.sortingOrder = backdrop.sortingOrder;
        renderer.color = backdrop.color;
        renderer.sprite = Sprite.Create(source.texture, rect, new Vector2(0.5f, 0.5f),
            source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        return renderer;
    }

    private void LayoutGameplayBackdrop(float width)
    {
        float halfWidth = Mathf.Max(width * 0.5f + Mathf.Abs(originalBackdrop.center.x), originalBackdrop.extents.x) + 0.02f;
        float artBottom = originalBackdrop.min.y + originalBackdrop.size.y * 0.088f + launcherOffset;
        float artTop = originalBackdrop.min.y + originalBackdrop.size.y * 0.263f + launcherOffset;
        float edge = gameCamera.orthographicSize + 0.02f;
        LayoutBackdropBand(0, halfWidth, -edge, artBottom);
        LayoutBackdropBand(1, halfWidth, artBottom, artTop);
        LayoutBackdropBand(2, halfWidth, artTop, edge);
    }

    private void LayoutBackdropBand(int index, float halfWidth, float bottom, float top)
    {
        float left = originalBackdrop.min.x;
        float right = originalBackdrop.max.x;
        SetSpriteRect(backdropBands[index], left, right, bottom, top);
        SetSpriteRect(backdropExtensions[index * 2], originalBackdrop.center.x - halfWidth, left, bottom, top);
        SetSpriteRect(backdropExtensions[index * 2 + 1], right, originalBackdrop.center.x + halfWidth, bottom, top);
    }

    private static void SetSpriteRect(SpriteRenderer renderer, float left, float right, float bottom, float top)
    {
        Bounds sprite = renderer.sprite.bounds;
        Vector3 scale = new Vector3((right - left) / sprite.size.x, (top - bottom) / sprite.size.y, 1f);
        Transform target = renderer.transform;
        target.localScale = scale;
        target.localPosition = new Vector3((left + right) * 0.5f - sprite.center.x * scale.x,
            (bottom + top) * 0.5f - sprite.center.y * scale.y, target.localPosition.z);
    }

    private void OnDestroy()
    {
        backdropBands.AddRange(backdropExtensions);
        foreach (SpriteRenderer band in backdropBands)
        {
            if (band != null)
                Destroy(band.sprite);
        }
    }
}
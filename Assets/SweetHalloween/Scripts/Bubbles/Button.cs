using UnityEngine;
using UnityEngine.UI;

public class Button : MonoBehaviour
{
    private UnityEngine.UI.Button swap;
    private RectTransform swapRect;
    private RectTransform canvasRect;
    private Grid reserve;
    private Camera gameplayCamera;

    private void Start()
    {
        gameplayCamera = Camera.main;
        var game = gameplayCamera != null ? gameplayCamera.GetComponent<mainscript>() : null;
        var canvasObject = GameObject.Find("Canvas");
        if (game == null || canvasObject == null || !canvasObject.TryGetComponent(out Canvas canvas))
            return;

        reserve = game.boxSecond.GetComponent<Grid>();
        canvasRect = (RectTransform)canvas.transform;

        var control = new GameObject("Swap reserve bubble", typeof(RectTransform), typeof(Image), typeof(UnityEngine.UI.Button));
        control.transform.SetParent(canvasRect, false);
        control.transform.SetAsFirstSibling();
        swapRect = (RectTransform)control.transform;
        swapRect.sizeDelta = new Vector2(126f, 115f);
        var hitArea = control.GetComponent<Image>();
        hitArea.color = Color.clear;
        swap = control.GetComponent<UnityEngine.UI.Button>();
        swap.targetGraphic = hitArea;
        swap.transition = Selectable.Transition.None;
        swap.onClick.AddListener(game.ChangeBoost);

        var label = new GameObject("Swap label", typeof(RectTransform)).AddComponent<Text>();
        label.transform.SetParent(swapRect, false);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 20;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.text = "SWAP";
        label.color = new Color(1f, 0.9f, 0.62f);
        label.raycastTarget = false;
        label.rectTransform.anchorMin = new Vector2(1.06f, 0.32f);
        label.rectTransform.anchorMax = new Vector2(1.78f, 0.68f);
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.gameObject.AddComponent<Outline>().effectColor = new Color(0.12f, 0.04f, 0.18f);

        if (TryGetComponent(out Collider2D previousHitArea))
            previousHitArea.enabled = false;
        Update();
    }

    private void Update()
    {
        if (swap == null || gameplayCamera == null)
            return;
        bool visible = reserve != null && reserve.Busy != null && GamePlay.Instance != null
            && GamePlay.Instance.GameStatus == GameState.Playing;
        swap.gameObject.SetActive(visible);
        if (!visible)
            return;

        swap.interactable = !Grid.waitForAnim && !mainscript.StopControl && mainscript.Instance.newBall2 == null;
        Vector2 screen = gameplayCamera.WorldToScreenPoint(reserve.transform.position);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, gameplayCamera, out Vector2 local))
            swapRect.anchoredPosition = local;
    }
}

using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DrawLine : MonoBehaviour
{
    private static bool aiming;
    private static readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    Color col;

    public static Vector2[] waypoints = new Vector2[3];
    public float addAngle = 90;
    public GameObject pointer;
    GameObject[] pointers = new GameObject[15];
    GameObject[] pointers2 = new GameObject[3];

    // Use this for initialization
    void Start()
    {
        GeneratePoints();
        GeneratePositionsPoints();
        HidePoints();
        waypoints[0] = transform.position;
        waypoints[1] = transform.position+Vector3.up*5;
    }

    void HidePoints()
    {
        foreach (GameObject item in pointers)
        {
            item.GetComponent<SpriteRenderer>().enabled = false;
        }

        foreach (GameObject item in pointers2)
        {
            item.GetComponent<SpriteRenderer>().enabled = false;
        }

    }

    private void GeneratePositionsPoints()
    {
        if (mainscript.Instance.boxCatapult.GetComponent<Grid>().Busy != null)
        {
            col = new Color(1f, 0.88f, 0.63f);
            col.a = 1;
        }

        HidePoints();

        for (int i = 0; i < pointers.Length; i++)
        {
            Vector2 AB = waypoints[1] - waypoints[0];
            AB = AB.normalized;
            float step = i / 1.5f;

            if (step < (waypoints[1] - waypoints[0]).magnitude)
            {
                pointers[i].GetComponent<SpriteRenderer>().enabled = true;
                pointers[i].transform.position = waypoints[0] + (step * AB);
                pointers[i].GetComponent<SpriteRenderer>().color = col;
                pointers[i].GetComponent<LinePoint>().startPoint = pointers[i].transform.position;
                pointers[i].GetComponent<LinePoint>().nextPoint = pointers[i].transform.position;
                if (i > 0)
                    pointers[i - 1].GetComponent<LinePoint>().nextPoint = pointers[i].transform.position;
            }
        }
        for (int i = 0; i < pointers2.Length; i++)
        {
            Vector2 AB = waypoints[2] - waypoints[1];
            AB = AB.normalized;
            float step = i / 2f;

            if (step < (waypoints[2] - waypoints[1]).magnitude)
            {
                pointers2[i].GetComponent<SpriteRenderer>().enabled = true;
                pointers2[i].transform.position = waypoints[1] + (step * AB);
                pointers2[i].GetComponent<SpriteRenderer>().color = col;
                pointers2[i].GetComponent<LinePoint>().startPoint = pointers2[i].transform.position;
                pointers2[i].GetComponent<LinePoint>().nextPoint = pointers2[i].transform.position;
                if (i > 0)
                    pointers2[i - 1].GetComponent<LinePoint>().nextPoint = pointers2[i].transform.position;
            }
        }
    }

    void GeneratePoints()
    {
        for (int i = 0; i < pointers.Length; i++)
        {
            pointers[i] = Instantiate(pointer, transform.position, transform.rotation) as GameObject;
            pointers[i].transform.parent = transform;
        }
        for (int i = 0; i < pointers2.Length; i++)
        {
            pointers2[i] = Instantiate(pointer, transform.position, transform.rotation) as GameObject;
            pointers2[i].transform.parent = transform;
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            CancelAim();
            aiming = GamePlay.Instance != null && GamePlay.Instance.GameStatus == GameState.Playing
                && !Grid.waitForAnim && Camera.main.pixelRect.Contains(Input.mousePosition) && !PointerOverUi()
                && !mainscript.Instance.BoardBusy && mainscript.Instance.Session.Aim();
        }
        if (GamePlay.Instance == null || GamePlay.Instance.GameStatus != GameState.Playing) CancelAim();

        if (!aiming || !Input.GetMouseButton(0) || Grid.waitForAnim || mainscript.StopControl || GamePlay.Instance == null
            || GamePlay.Instance.GameStatus != GameState.Playing)
        {
            HidePoints();
            return;
        }

        var shot = mainscript.Instance.boxCatapult.GetComponent<Grid>().Busy;
        Vector2 aim = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        if (shot == null || aim.y <= mainscript.Instance.MinimumAimY || !Camera.main.pixelRect.Contains(Input.mousePosition))
        {
            HidePoints();
            return;
        }

        Vector2 origin = shot.transform.position;
        Vector2 direction = (aim - origin).normalized;
        if (direction.sqrMagnitude == 0f)
        {
            HidePoints();
            return;
        }

        Predict(shot, direction);
        GeneratePositionsPoints();
    }

    // Vertical top shares the Border layer, but StopBall attaches there.
    public static bool Reflects(Collider2D surface) =>
        surface && surface.gameObject.layer == LayerMask.NameToLayer("Border") &&
        !(LevelData.mode == ModeGame.Vertical && surface.gameObject == mainscript.Instance.TopBorder);

    public static void Predict(GameObject shot, Vector2 direction)
    {
        Vector2 origin = shot.transform.position;
        const float distance = 18f;
        int mask = LayerMask.GetMask("Ball", "Border", "TopBorder");
        var circle = shot.GetComponent<CircleCollider2D>();
        float radius = circle.radius * Mathf.Max(Mathf.Abs(shot.transform.lossyScale.x), Mathf.Abs(shot.transform.lossyScale.y));
        RaycastHit2D hit = AimHit(origin, radius, direction, distance, mask);
        waypoints[0] = origin;
        waypoints[1] = hit.collider != null ? hit.centroid : origin + direction * distance;
        waypoints[2] = waypoints[1];

        if (Reflects(hit.collider))
        {
            Vector2 rebound = Vector2.Reflect(direction, hit.normal);
            Vector2 nextOrigin = hit.centroid + rebound * 0.02f;
            RaycastHit2D next = AimHit(nextOrigin, radius, rebound, distance, mask);
            waypoints[2] = next.collider != null ? next.centroid : nextOrigin + rebound * distance;
        }

    }

    public static bool CanReleaseShot()
    {
        return aiming && !Grid.waitForAnim && Camera.main.pixelRect.Contains(Input.mousePosition) && !PointerOverUi();
    }

    public static void CancelAim()
    {
        aiming = false;
        if (mainscript.Instance != null) mainscript.Instance.Session.CancelAim();
    }

    void LateUpdate()
    {
        if (Input.GetMouseButtonUp(0)) CancelAim();
    }

    private void OnDisable()
    {
        CancelAim();
    }

    private static bool PointerOverUi()
    {
        var events = EventSystem.current;
        if (events == null)
            return false;

        // Raycast at the current pointer position, including touch events that emulate the mouse.
        events.RaycastAll(new PointerEventData(events) { position = Input.mousePosition }, uiHits);
        bool overUi = uiHits.Exists(hit => hit.module is GraphicRaycaster &&
            (ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit.gameObject) != null ||
             ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject) != null ||
             ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject) != null));
        uiHits.Clear();
        return overUi;
    }

    private static RaycastHit2D AimHit(Vector2 origin, float radius, Vector2 direction, float distance, int mask)
    {
        foreach (var hit in Physics2D.CircleCastAll(origin, radius, direction, distance, mask))
        {
            if (hit.distance > 0f && hit.collider.name != "GameOverBorder"
                && hit.collider.name != "borderForRoundedLevels")
                return hit;
        }

        return default;
    }
}

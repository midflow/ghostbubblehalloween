using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Plugins.SmartLevelsMap.Scripts
{
    public class MapCamera : MonoBehaviour
    {
        private const float DragThreshold = 10f;
        private Vector2 previousPosition;
        private Vector2 pressPosition;
        private bool trackingPointer;
        private bool dragging;
        private bool pinching;
        private float previousPinchDistance;
        private float initialZoom;
        private float maxZoom;
        private float suppressSelectionUntil;

        public Camera Camera;
        public Bounds Bounds;

        public bool AllowsLevelSelection => !dragging && !pinching && Input.touchCount < 2
            && Time.unscaledTime >= suppressSelectionUntil;

        private void Awake()
        {
            initialZoom = Camera.orthographicSize;
            maxZoom = initialZoom * 1.35f;
        }

        private void OnDrawGizmos()
        {
            Gizmos.DrawWireCube(Bounds.center, Bounds.size);
        }

        private void Update()
        {
            if (Input.touchCount > 0)
            {
                HandleTouch();
                return;
            }

            if (pinching || Input.GetMouseButtonUp(0))
                EndGesture();

            Vector2 pointer = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
                BeginDrag(pointer, -1);
            if (Input.GetMouseButton(0))
                DragTo(pointer);
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && CanUsePointer(pointer, -1))
                ZoomAt(pointer, Mathf.Pow(0.86f, wheel));
        }

        private void HandleTouch()
        {
            Touch first = Input.GetTouch(0);
            if (Input.touchCount > 1)
            {
                Touch second = Input.GetTouch(1);
                trackingPointer = false;
                suppressSelectionUntil = Time.unscaledTime + 0.18f;
                bool overUi = !CanUsePointer(first.position, first.fingerId)
                    || !CanUsePointer(second.position, second.fingerId);
                float distance = Vector2.Distance(first.position, second.position);
                if (!overUi && pinching && previousPinchDistance > 0f && distance > 0f)
                    ZoomAt((first.position + second.position) * 0.5f, previousPinchDistance / distance);
                pinching = !overUi;
                previousPinchDistance = distance;
                return;
            }

            if (pinching)
            {
                EndGesture();
                return;
            }

            switch (first.phase)
            {
                case TouchPhase.Began:
                    BeginDrag(first.position, first.fingerId);
                    break;
                case TouchPhase.Moved:
                    DragTo(first.position);
                    break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    EndGesture();
                    break;
            }
        }

        private bool CanUsePointer(Vector2 position, int pointerId)
        {
            return Camera.pixelRect.Contains(position) && (EventSystem.current == null
                || !EventSystem.current.IsPointerOverGameObject(pointerId));
        }

        private void BeginDrag(Vector2 position, int pointerId)
        {
            trackingPointer = CanUsePointer(position, pointerId);
            pressPosition = previousPosition = position;
        }

        private void DragTo(Vector2 position)
        {
            if (!trackingPointer)
                return;
            if (!dragging && (position - pressPosition).sqrMagnitude < DragThreshold * DragThreshold)
                return;

            dragging = true;
            suppressSelectionUntil = Time.unscaledTime + 0.18f;
            Vector3 delta = Camera.ScreenToWorldPoint(previousPosition) - Camera.ScreenToWorldPoint(position);
            SetPosition(transform.position + delta);
            previousPosition = position;
        }

        private void EndGesture()
        {
            if (dragging || pinching)
                suppressSelectionUntil = Time.unscaledTime + 0.18f;
            dragging = false;
            pinching = false;
            trackingPointer = false;
        }

        private void ZoomAt(Vector2 pointer, float factor)
        {
            if (factor <= 0f || !float.IsFinite(factor))
                return;
            Vector3 anchor = Camera.ScreenToWorldPoint(pointer);
            Camera.orthographicSize = Mathf.Clamp(Camera.orthographicSize * factor, initialZoom * 0.52f, maxZoom);
            SetPosition(transform.position + anchor - Camera.ScreenToWorldPoint(pointer));
        }

        public void SetViewportZoomRange(float defaultZoom, float viewportLimit)
        {
            float relativeZoom = Camera.orthographicSize / initialZoom;
            initialZoom = defaultZoom;
            maxZoom = Mathf.Min(initialZoom * 1.35f, viewportLimit);
            Camera.orthographicSize = Mathf.Clamp(relativeZoom * initialZoom, initialZoom * 0.52f, maxZoom);
            SetPosition(transform.position);
        }

        public void SetPosition(Vector2 position)
        {
            float halfHeight = Camera.orthographicSize;
            float halfWidth = halfHeight * Camera.aspect;
            float x = ClampAxis(position.x, Bounds.min.x, Bounds.max.x, halfWidth);
            float y = ClampAxis(position.y, Bounds.min.y, Bounds.max.y, halfHeight);
            transform.position = new Vector3(x, y, transform.position.z);
        }

        private static float ClampAxis(float value, float min, float max, float halfSize)
        {
            return max - min < 2f * halfSize ? (min + max) * 0.5f : Mathf.Clamp(value, min + halfSize, max - halfSize);
        }
    }
}

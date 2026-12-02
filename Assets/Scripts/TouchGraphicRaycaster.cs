using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// GraphicRaycaster without the multi-display check. Once the audience display is activated, Unity's
// raycaster asks Display.RelativeMouseAt which screen a pointer is on; on Windows that answer is wrong for
// touches, so touches on the menus and windows were dropped. This one assumes every pointer is on this
// canvas's display. Otherwise it behaves like GraphicRaycaster (padding, reversed graphics, blocking objects).
[RequireComponent(typeof(Canvas))]
public sealed class TouchGraphicRaycaster : GraphicRaycaster {
    private readonly List<Graphic> hitGraphics = new List<Graphic>();
    private Canvas targetCanvas;

    private Canvas TargetCanvas {
        get {
            if (targetCanvas == null)
                targetCanvas = GetComponent<Canvas>();
            return targetCanvas;
        }
    }

    public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList) {
        Canvas canvas = TargetCanvas;

        if (canvas == null)
            return;

        IList<Graphic> graphics = GraphicRegistry.GetRaycastableGraphicsForCanvas(canvas);

        if (graphics == null || graphics.Count == 0)
            return;

        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : eventCamera;
        Vector2 position = eventData.position;

        Vector2 viewport = cam != null
            ? (Vector2)cam.ScreenToViewportPoint(position)
            : new Vector2(position.x / Screen.width, position.y / Screen.height);

        if (viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
            return;

        Ray ray = cam != null ? cam.ScreenPointToRay(position) : new Ray();
        float hitDistance = float.MaxValue;

        if (cam != null && blockingObjects != BlockingObjects.None) {
            float distanceToClip = Mathf.Approximately(0f, ray.direction.z)
                ? Mathf.Infinity
                : Mathf.Abs((cam.farClipPlane - cam.nearClipPlane) / ray.direction.z);

            if ((blockingObjects & BlockingObjects.ThreeD) != 0 &&
                Physics.Raycast(ray, out RaycastHit hit3D, distanceToClip, m_BlockingMask))
                hitDistance = hit3D.distance;

            if ((blockingObjects & BlockingObjects.TwoD) != 0) {
                RaycastHit2D hit2D = Physics2D.GetRayIntersection(ray, distanceToClip, m_BlockingMask);

                if (hit2D.collider != null)
                    hitDistance = Mathf.Min(hitDistance, hit2D.distance);
            }
        }

        hitGraphics.Clear();

        for (int i = 0; i < graphics.Count; i++) {
            Graphic graphic = graphics[i];

            if (!graphic.raycastTarget || graphic.canvasRenderer.cull || graphic.depth == -1)
                continue;

            if (!RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform, position, cam, graphic.raycastPadding))
                continue;

            if (cam != null && cam.WorldToScreenPoint(graphic.rectTransform.position).z > cam.farClipPlane)
                continue;

            if (graphic.Raycast(position, cam))
                hitGraphics.Add(graphic);
        }

        hitGraphics.Sort((a, b) => b.depth.CompareTo(a.depth));

        for (int i = 0; i < hitGraphics.Count; i++) {
            Graphic graphic = hitGraphics[i];
            Transform graphicTransform = graphic.transform;
            Vector3 forward = graphicTransform.forward;

            if (ignoreReversedGraphics) {
                bool facing = cam == null
                    ? Vector3.Dot(Vector3.forward, forward) > 0f
                    : Vector3.Dot(graphicTransform.position - cam.transform.position
                        - cam.transform.rotation * Vector3.forward * cam.nearClipPlane, forward) >= 0f;

                if (!facing)
                    continue;
            }

            float distance = 0f;

            if (cam != null) {
                distance = Vector3.Dot(forward, graphicTransform.position - ray.origin) / Vector3.Dot(forward, ray.direction);

                if (distance < 0f)
                    continue;
            }

            if (distance >= hitDistance)
                continue;

            resultAppendList.Add(new RaycastResult {
                gameObject = graphic.gameObject,
                module = this,
                distance = distance,
                screenPosition = position,
                displayIndex = canvas.targetDisplay,
                index = resultAppendList.Count,
                depth = graphic.depth,
                sortingLayer = canvas.sortingLayerID,
                sortingOrder = canvas.sortingOrder,
                worldPosition = ray.origin + ray.direction * distance,
                worldNormal = -forward
            });
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Physics2DRaycaster without the multi-display check. Once the audience display is activated, Unity's
// raycaster asks Display.RelativeMouseAt which screen a pointer is on; on Windows that answer is wrong for
// touches, so touches on the table were dropped. This one assumes every pointer is on this camera's display.
[RequireComponent(typeof(Camera))]
public sealed class TouchPhysics2DRaycaster : Physics2DRaycaster {
    public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList) {
        Camera cam = eventCamera;

        if (cam == null)
            return;

        Vector2 position = eventData.position;

        if (!cam.pixelRect.Contains(position))
            return;

        Ray ray = cam.ScreenPointToRay(position);
        float directionZ = ray.direction.z;
        float distance = Mathf.Approximately(0f, directionZ)
            ? Mathf.Infinity
            : Mathf.Abs((cam.farClipPlane - cam.nearClipPlane) / directionZ);

        RaycastHit2D[] hits = Physics2D.GetRayIntersectionAll(ray, distance, finalEventMask);
        int count = maxRayIntersections == 0 ? hits.Length : Mathf.Min(hits.Length, maxRayIntersections);

        for (int i = 0; i < count; i++) {
            RaycastHit2D hit = hits[i];
            Renderer renderer = hit.collider.GetComponent<Renderer>();

            resultAppendList.Add(new RaycastResult {
                gameObject = hit.collider.gameObject,
                module = this,
                distance = hit.distance,
                worldPosition = hit.point,
                worldNormal = hit.normal,
                screenPosition = position,
                displayIndex = cam.targetDisplay,
                index = resultAppendList.Count,
                sortingLayer = renderer != null ? renderer.sortingLayerID : 0,
                sortingOrder = renderer != null ? renderer.sortingOrder : 0
            });
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

public sealed class MinimapCameraBounds : MaskableGraphic
{
    private static readonly Color32 LineColor = new Color32(255, 244, 199, 220);
    private static readonly Color32 FillColor = new Color32(255, 244, 199, 25);
    private Bounds mapBounds;
    private Vector2 center;
    private Vector2 halfWidth;
    private Vector2 halfDepth;
    private bool visible;

    public void Refresh(Bounds bounds, Camera camera, float groundHeight)
    {
        if (camera == null || !camera.isActiveAndEnabled || bounds.size.x <= 0f)
        {
            if (visible)
            {
                visible = false;
                SetVerticesDirty();
            }
            return;
        }

        Vector3 focus = ProjectCenter(camera, bounds, groundHeight, out float distance, out float pitch);
        float halfHeight = camera.orthographic
            ? camera.orthographicSize
            : (distance + camera.nearClipPlane) * Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad);
        Vector3 cameraRight = camera.transform.right;
        Vector2 right = new Vector2(cameraRight.x, cameraRight.z).normalized;
        Vector2 forward = new Vector2(-right.y, right.x);
        Vector2 nextCenter = new Vector2(focus.x, focus.z);
        Vector2 nextHalfWidth = right * (halfHeight * camera.aspect);
        Vector2 nextHalfDepth = forward * (halfHeight / Mathf.Max(pitch, .6f));

        if (visible && mapBounds == bounds && center.Equals(nextCenter) &&
            halfWidth.Equals(nextHalfWidth) && halfDepth.Equals(nextHalfDepth))
            return;

        visible = true;
        mapBounds = bounds;
        center = nextCenter;
        halfWidth = nextHalfWidth;
        halfDepth = nextHalfDepth;
        SetVerticesDirty();
    }

    public static Vector3 ProjectCenter(Camera camera, Bounds bounds, float groundHeight,
        out float distance, out float pitch)
    {
        Ray ray = camera.ViewportPointToRay(new Vector3(.5f, .5f));
        // Bound the projection at shallow angles so the rectangle stays stable near the horizon.
        pitch = Mathf.Max(-ray.direction.y, .35f);
        distance = Mathf.Clamp((ray.origin.y - groundHeight) / pitch, 0f, bounds.size.x * 1.5f);
        return ray.GetPoint(distance);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!visible)
            return;

        Rect rect = rectTransform.rect;
        Vector3 min = mapBounds.min;
        Vector2 scale = new Vector2(rect.width / mapBounds.size.x, rect.height / mapBounds.size.z);
        Vector2 origin = rect.min + Vector2.Scale(center - new Vector2(min.x, min.z), scale);
        Vector2 width = Vector2.Scale(halfWidth, scale);
        Vector2 depth = Vector2.Scale(halfDepth, scale);
        Vector2 lowerLeft = origin - width - depth;
        Vector2 upperLeft = origin - width + depth;
        Vector2 upperRight = origin + width + depth;
        Vector2 lowerRight = origin + width - depth;

        AddQuad(mesh, lowerLeft, upperLeft, upperRight, lowerRight, FillColor);
        AddEdge(mesh, lowerLeft, upperLeft);
        AddEdge(mesh, upperLeft, upperRight);
        AddEdge(mesh, upperRight, lowerRight);
        AddEdge(mesh, lowerRight, lowerLeft);
    }

    private static void AddEdge(VertexHelper mesh, Vector2 start, Vector2 end)
    {
        Vector2 direction = end - start;
        Vector2 cap = direction.normalized * 1.5f;
        Vector2 offset = new Vector2(-cap.y, cap.x);
        AddQuad(mesh, start - cap + offset, end + cap + offset,
            end + cap - offset, start - cap - offset, LineColor);
    }

    private static void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero);
        mesh.AddVert(b, color, Vector2.zero);
        mesh.AddVert(c, color, Vector2.zero);
        mesh.AddVert(d, color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}

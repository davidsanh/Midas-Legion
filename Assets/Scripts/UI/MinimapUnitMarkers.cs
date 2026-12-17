using UnityEngine;
using UnityEngine.UI;

public sealed class MinimapUnitMarkers : MaskableGraphic
{
    private const float Radius = 3.5f;
    private const int Segments = 12;
    private static readonly Color32 EnemyColor = new Color32(255, 56, 48, 255);
    private static readonly Color32 PlayerColor = new Color32(75, 235, 88, 255);
    private static readonly Color32 RimColor = new Color32(27, 20, 20, 255);
    private static readonly Vector2[] Circle = BuildCircle();
    private Bounds bounds;
    public void Refresh(Bounds captureBounds)
    {
        bounds = captureBounds;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (bounds.size.x <= 0f)
            return;

        Rect rect = rectTransform.rect;
        if (rect.width < Radius * 2f || rect.height < Radius * 2f)
            return;

        if (UnitManager.Instance == null)
            return;

        var units = UnitManager.Instance.AllUnits;
        for (int index = 0; index < units.Count; index++)
        {
            UnitBehavior unit = units[index];
            if (unit == null || !unit.isActiveAndEnabled || unit.IsPlacementGhost ||
                unit.CurrentState == UnitState.Dead)
                continue;

            Vector2 point = MapPoint(unit.transform.position, rect);
            if (!rect.Contains(point))
                continue;

            Vector2 center = new Vector2(
                Mathf.Clamp(point.x, rect.xMin + Radius, rect.xMax - Radius),
                Mathf.Clamp(point.y, rect.yMin + Radius, rect.yMax - Radius));
            Color32 dotColor = unit.Faction == Faction.Player ? PlayerColor : EnemyColor;
            int first = mesh.currentVertCount;
            mesh.AddVert(center, dotColor, Vector2.zero);
            for (int i = 0; i < Segments; i++)
            {
                mesh.AddVert(center + Circle[i] * .72f, dotColor, Vector2.zero);
                mesh.AddVert(center + Circle[i], RimColor, Vector2.zero);
            }
            for (int i = 0; i < Segments; i++)
            {
                int inner = first + 1 + i * 2;
                int next = first + 1 + ((i + 1) % Segments) * 2;
                mesh.AddTriangle(first, next, inner);
                mesh.AddTriangle(inner, next, next + 1);
                mesh.AddTriangle(inner, next + 1, inner + 1);
            }
        }
    }

    private Vector2 MapPoint(Vector3 worldPosition, Rect rect)
    {
        Vector3 min = bounds.min;
        return new Vector2(
            rect.xMin + rect.width * (worldPosition.x - min.x) / bounds.size.x,
            rect.yMin + rect.height * (worldPosition.z - min.z) / bounds.size.z);
    }

    private static Vector2[] BuildCircle()
    {
        var circle = new Vector2[Segments];
        for (int i = 0; i < Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            circle[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius;
        }
        return circle;
    }
}

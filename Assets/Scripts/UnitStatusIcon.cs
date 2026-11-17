using UnityEngine;
using UnityEngine.UI;

/// <summary>A small circular status badge, drawn without a texture or font dependency.</summary>
public sealed class UnitStatusIcon : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        Vector2 center = rect.center;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
        const int segments = 40;
        Color rim = new Color(.65f, .9f, 1f, color.a);
        mesh.AddVert(center, color, Vector2.zero);
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(center + direction * radius * .78f, color, Vector2.zero);
            mesh.AddVert(center + direction * radius, rim, Vector2.zero);
        }
        for (int i = 0; i < segments; i++)
        {
            int inner = 1 + i * 2;
            int next = 1 + ((i + 1) % segments) * 2;
            mesh.AddTriangle(0, next, inner);
            mesh.AddTriangle(inner, next, next + 1);
            mesh.AddTriangle(inner, next + 1, inner + 1);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>A resolution-independent filled circle with a configurable ring.</summary>
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LevelSelectCircleGraphic : MaskableGraphic
{
    [SerializeField] private Color _fillColor = new(0.08f, 0.10f, 0.15f, 1f);
    [SerializeField] private Color _ringColor = new(0.25f, 0.80f, 0.88f, 1f);
    [SerializeField, Range(0f, 0.48f)] private float _ringThickness = 0.12f;
    [SerializeField, Range(12, 96)] private int _segments = 48;

    public Color FillColor => _fillColor;
    public Color RingColor => _ringColor;

    public void Configure(Color fill, Color ring, float ringThickness = 0.12f)
    {
        _fillColor = fill;
        _ringColor = ring;
        _ringThickness = Mathf.Clamp(ringThickness, 0f, 0.48f);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        Vector2 center = rect.center;
        float outerRadius = Mathf.Min(rect.width, rect.height) * 0.5f;
        float innerRadius = outerRadius * (1f - _ringThickness);
        int segments = Mathf.Clamp(_segments, 12, 96);
        Color tint = color;
        Color fill = Multiply(_fillColor, tint);
        Color ring = Multiply(_ringColor, tint);

        int centerIndex = vh.currentVertCount;
        vh.AddVert(center, fill, new Vector2(0.5f, 0.5f));
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 uv = direction * 0.5f + Vector2.one * 0.5f;
            vh.AddVert(center + direction * innerRadius, fill, uv);
        }
        for (int i = 0; i < segments; i++)
            vh.AddTriangle(centerIndex, centerIndex + i + 1, centerIndex + i + 2);

        int ringStart = vh.currentVertCount;
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            vh.AddVert(center + direction * innerRadius, ring,
                direction * 0.46f + Vector2.one * 0.5f);
            vh.AddVert(center + direction * outerRadius, ring,
                direction * 0.5f + Vector2.one * 0.5f);
        }
        for (int i = 0; i < segments; i++)
        {
            int current = ringStart + i * 2;
            int next = current + 2;
            vh.AddTriangle(current, next, current + 1);
            vh.AddTriangle(current + 1, next, next + 1);
        }
    }

    private static Color Multiply(Color a, Color b)
        => new(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
}

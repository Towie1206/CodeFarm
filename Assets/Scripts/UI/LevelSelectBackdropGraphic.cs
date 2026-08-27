using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lightweight vector backdrop for the authored Level Select scene. It keeps
/// the map crisp at every CanvasScaler resolution without requiring a bitmap.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LevelSelectBackdropGraphic : MaskableGraphic
{
    [SerializeField] private Color _topColor = new(0.055f, 0.086f, 0.14f, 1f);
    [SerializeField] private Color _bottomColor = new(0.025f, 0.035f, 0.065f, 1f);
    [SerializeField] private Color _horizonColor = new(0.16f, 0.30f, 0.31f, 0.16f);
    [SerializeField] private Color _fieldLineColor = new(0.25f, 0.80f, 0.88f, 0.055f);

    public void Configure(Color top, Color bottom, Color horizon, Color fieldLines)
    {
        _topColor = top;
        _bottomColor = bottom;
        _horizonColor = horizon;
        _fieldLineColor = fieldLines;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();

        int start = vh.currentVertCount;
        vh.AddVert(new Vector3(rect.xMin, rect.yMin), _bottomColor, Vector2.zero);
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), _topColor, Vector2.up);
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), _topColor, Vector2.one);
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), _bottomColor, Vector2.right);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);

        float horizonY = Mathf.Lerp(rect.yMin, rect.yMax, 0.49f);
        AddQuad(vh,
            new Vector2(rect.xMin, horizonY - 1f),
            new Vector2(rect.xMin, horizonY + 1f),
            new Vector2(rect.xMax, horizonY + 1f),
            new Vector2(rect.xMax, horizonY - 1f),
            _horizonColor);

        Vector2 vanishingPoint = new(rect.center.x, horizonY);
        const int fieldLines = 13;
        for (int i = 0; i < fieldLines; i++)
        {
            float t = i / (float)(fieldLines - 1);
            float bottomX = Mathf.Lerp(rect.xMin - rect.width * 0.10f,
                rect.xMax + rect.width * 0.10f, t);
            AddLine(vh, new Vector2(bottomX, rect.yMin), vanishingPoint, 1.4f,
                _fieldLineColor);
        }

        for (int i = 1; i <= 5; i++)
        {
            float t = i / 6f;
            float y = Mathf.Lerp(horizonY, rect.yMin, t * t);
            AddLine(vh, new Vector2(rect.xMin, y), new Vector2(rect.xMax, y),
                1.2f, _fieldLineColor);
        }
    }

    private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 delta = b - a;
        if (delta.sqrMagnitude < 0.001f) return;
        Vector2 normal = new(-delta.y, delta.x);
        normal = normal.normalized * (width * 0.5f);
        AddQuad(vh, a - normal, a + normal, b + normal, b - normal, color);
    }

    private static void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c,
        Vector2 d, Color color)
    {
        int start = vh.currentVertCount;
        vh.AddVert(a, color, Vector2.zero);
        vh.AddVert(b, color, Vector2.up);
        vh.AddVert(c, color, Vector2.one);
        vh.AddVert(d, color, Vector2.right);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }
}

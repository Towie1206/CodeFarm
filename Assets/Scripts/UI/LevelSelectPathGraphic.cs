using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws the winding dotted route behind the authored mission nodes.
/// Points are serialized so the route is inspectable in the Unity Inspector.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LevelSelectPathGraphic : MaskableGraphic
{
    [SerializeField] private Vector2[] _points;
    [SerializeField, Min(4)] private int _dotsPerSegment = 12;
    [SerializeField, Min(1f)] private float _dotRadius = 4.5f;
    [SerializeField] private Color _lockedColor = new(0.22f, 0.27f, 0.36f, 0.86f);
    [SerializeField] private Color _currentColor = new(0.25f, 0.80f, 0.88f, 0.95f);
    [SerializeField] private Color _completeColor = new(0.37f, 0.88f, 0.42f, 0.95f);
    [SerializeField] private int _highestLevel;

    public int PointCount => _points?.Length ?? 0;

    public void Configure(Vector2[] points, Color locked, Color current, Color complete)
    {
        _points = points != null ? (Vector2[])points.Clone() : null;
        _lockedColor = locked;
        _currentColor = current;
        _completeColor = complete;
        SetVerticesDirty();
    }

    public void SetProgress(int highestLevel)
    {
        _highestLevel = Mathf.Max(0, highestLevel);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_points == null || _points.Length < 2) return;

        Rect rect = GetPixelAdjustedRect();
        Vector2 center = rect.center;
        int dots = Mathf.Max(4, _dotsPerSegment);
        Color tint = color;

        for (int segment = 0; segment < _points.Length - 1; segment++)
        {
            Vector2 start = center + _points[segment];
            Vector2 end = center + _points[segment + 1];
            float direction = segment % 2 == 0 ? 1f : -1f;
            Vector2 control = (start + end) * 0.5f + Vector2.up * (28f * direction);
            Color segmentColor = segment < _highestLevel
                ? _completeColor
                : segment == _highestLevel ? _currentColor : _lockedColor;
            segmentColor = Multiply(segmentColor, tint);

            Vector2 previous = Quadratic(start, control, end, 0f);
            for (int sample = 1; sample <= 24; sample++)
            {
                Vector2 point = Quadratic(start, control, end, sample / 24f);
                AddLine(vh, previous, point, 2f,
                    new Color(segmentColor.r, segmentColor.g, segmentColor.b,
                        segmentColor.a * 0.25f));
                previous = point;
            }

            for (int dot = 1; dot < dots; dot++)
            {
                float t = dot / (float)dots;
                AddCircle(vh, Quadratic(start, control, end, t), _dotRadius,
                    segmentColor, 12);
            }
        }
    }

    private static Vector2 Quadratic(Vector2 a, Vector2 control, Vector2 b, float t)
    {
        float inverse = 1f - t;
        return inverse * inverse * a + 2f * inverse * t * control + t * t * b;
    }

    private static void AddCircle(VertexHelper vh, Vector2 center, float radius,
        Color circleColor, int segments)
    {
        int centerIndex = vh.currentVertCount;
        vh.AddVert(center, circleColor, new Vector2(0.5f, 0.5f));
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            vh.AddVert(center + direction * radius, circleColor,
                direction * 0.5f + Vector2.one * 0.5f);
        }
        for (int i = 0; i < segments; i++)
            vh.AddTriangle(centerIndex, centerIndex + i + 1, centerIndex + i + 2);
    }

    private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float width, Color lineColor)
    {
        Vector2 delta = b - a;
        if (delta.sqrMagnitude < 0.001f) return;
        Vector2 normal = new(-delta.y, delta.x);
        normal = normal.normalized * (width * 0.5f);
        int start = vh.currentVertCount;
        vh.AddVert(a - normal, lineColor, Vector2.zero);
        vh.AddVert(a + normal, lineColor, Vector2.up);
        vh.AddVert(b + normal, lineColor, Vector2.one);
        vh.AddVert(b - normal, lineColor, Vector2.right);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }

    private static Color Multiply(Color a, Color b)
        => new(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
}

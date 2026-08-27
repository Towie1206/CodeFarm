using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Drag handle shared by all runtime code windows.</summary>
[DisallowMultipleComponent]
public sealed class CodeWindowDragHandle : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IPointerDownHandler
{
    private RectTransform _target;
    private RectTransform _bounds;
    private Canvas _canvas;
    private Action _onFocus;

    public void Configure(RectTransform target, RectTransform bounds, Action onFocus)
    {
        _target = target;
        _bounds = bounds;
        _onFocus = onFocus;
        _canvas = target != null ? target.GetComponentInParent<Canvas>() : null;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _onFocus?.Invoke();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        _onFocus?.Invoke();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_target == null) return;
        float scale = _canvas != null ? Mathf.Max(0.01f, _canvas.scaleFactor) : 1f;
        _target.anchoredPosition += eventData.delta / scale;
        ClampToBounds();
    }

    private void ClampToBounds()
    {
        if (_bounds == null || _target == null) return;
        Bounds windowBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_bounds, _target);
        Rect limit = _bounds.rect;
        Vector2 correction = Vector2.zero;

        if (windowBounds.min.x < limit.xMin) correction.x += limit.xMin - windowBounds.min.x;
        if (windowBounds.max.x > limit.xMax) correction.x -= windowBounds.max.x - limit.xMax;
        if (windowBounds.min.y < limit.yMin) correction.y += limit.yMin - windowBounds.min.y;
        if (windowBounds.max.y > limit.yMax) correction.y -= windowBounds.max.y - limit.yMax;

        _target.anchoredPosition += correction;
    }
}

using System.Collections;
using UnityEngine;

/// <summary>Small reusable open transition for terminal-style panels.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public sealed class UIThemeMotion : MonoBehaviour
{
    private RectTransform _target;
    private CanvasGroup _group;
    private Coroutine _routine;

    public void Prepare(RectTransform target)
    {
        _target = target != null ? target : transform as RectTransform;
        EnsureCanvasGroup();
        if (Application.isPlaying && isActiveAndEnabled)
        {
            Play();
        }
        else
        {
            // UI authoring tools also call Prepare while baking scene objects.
            // Coroutines cannot run in Edit Mode, so keep the authored preview
            // fully visible and let OnEnable animate it once the game runs.
            if (_group != null) _group.alpha = 1f;
            if (_target != null) _target.localScale = Vector3.one;
        }
    }

    private void OnEnable()
    {
        EnsureCanvasGroup();
        if (_target != null) Play();
    }

    private void OnDisable()
    {
        _routine = null;
    }

    private void Play()
    {
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(AnimateOpen());
    }

    private IEnumerator AnimateOpen()
    {
        const float duration = 0.16f;
        float elapsed = 0f;
        CanvasGroup group = EnsureCanvasGroup();
        if (group == null || _target == null) yield break;
        group.alpha = 0f;
        _target.localScale = Vector3.one * 0.97f;

        while (elapsed < duration)
        {
            if (group == null || _target == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            group.alpha = t;
            _target.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, t);
            yield return null;
        }

        group.alpha = 1f;
        _target.localScale = Vector3.one;
        _routine = null;
    }

    private CanvasGroup EnsureCanvasGroup()
    {
        if (_group == null) _group = GetComponent<CanvasGroup>();
        if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
        return _group;
    }
}

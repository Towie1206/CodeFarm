using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Serialized references and pointer/focus behaviour for one authored journey
/// node. Progression remains owned by LevelSelectUI; this class is presentation
/// only and never mutates level data.
/// </summary>
public sealed class LevelSelectCardView : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [Header("Level identity")]
    public int levelId;

    [Header("Authored node references")]
    public RectTransform nodeTransform;
    public LevelSelectCircleGraphic haloGraphic;
    public LevelSelectCircleGraphic nodeGraphic;
    public TMP_Text numberText;
    public TMP_Text conceptText;
    public TMP_Text statusText;
    public GameObject lockIcon;
    public GameObject checkIcon;
    public GameObject currentMarker;
    public Button nodeButton;

    [System.NonSerialized] public bool isUnlocked;
    [System.NonSerialized] public bool isCurrent;
    [System.NonSerialized] public bool isCompleted;

    private LevelSelectUI _owner;
    private bool _pointerInside;
    private bool _selected;
    private bool _previewed;
    private Vector3 _targetScale = Vector3.one;

    public void Bind(LevelSelectUI owner)
    {
        _owner = owner;
    }

    public void SetPreviewed(bool previewed)
    {
        _previewed = previewed;
        _targetScale = previewed ? Vector3.one * 1.075f : Vector3.one;
        if (!Application.isPlaying && nodeTransform != null)
            nodeTransform.localScale = _targetScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _pointerInside = true;
        NotifyPreviewState();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _pointerInside = false;
        NotifyPreviewState();
    }

    public void OnSelect(BaseEventData eventData)
    {
        _selected = true;
        NotifyPreviewState();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        _selected = false;
        NotifyPreviewState();
    }

    private void OnDisable()
    {
        _pointerInside = false;
        _selected = false;
        _previewed = false;
        _targetScale = Vector3.one;
        if (nodeTransform != null) nodeTransform.localScale = Vector3.one;
    }

    private void Update()
    {
        if (nodeTransform == null) return;
        float speed = _previewed ? 16f : 12f;
        nodeTransform.localScale = Vector3.Lerp(nodeTransform.localScale,
            _targetScale, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
    }

    private void NotifyPreviewState()
    {
        if (_owner == null) return;
        _owner.HandleNodePreview(this, _pointerInside || _selected);
    }
}

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Holds the state of a collapsible panel so other runtime UI can close it
/// without leaving the tab label out of sync.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class CollapsiblePanelToggle : MonoBehaviour
{
    // Serialized so an authored tab is already functional during OnEnable,
    // before its owning UI controller reaches Start().
    [SerializeField] private GameObject _targetPanel;
    [SerializeField] private TMP_Text _labelText;
    [SerializeField] private string _label;
    private Action<bool> _onVisibilityChanged;
    private Button _button;

    public bool IsExpanded { get; private set; }

    private void OnEnable()
    {
        BindButton();
        SyncFromPanel();
    }

    public void Configure(GameObject targetPanel, TMP_Text labelText, string label,
        Action<bool> onVisibilityChanged)
    {
        _targetPanel = targetPanel;
        _labelText = labelText;
        _label = label;
        _onVisibilityChanged = onVisibilityChanged;
        BindButton();
        SyncFromPanel();
    }

    public void Toggle()
    {
        // activeSelf is the source of truth. This remains correct if another
        // controller (Research/Pause/tutorial flow) changed the panel directly.
        bool expanded = _targetPanel != null ? !_targetPanel.activeSelf : !IsExpanded;
        SetExpanded(expanded);
    }

    public void SetExpanded(bool expanded)
    {
        IsExpanded = expanded;
        if (_targetPanel != null) _targetPanel.SetActive(expanded);
        if (_labelText != null) _labelText.text = CollapsibleUI.BuildLabel(_label, expanded);
        _onVisibilityChanged?.Invoke(expanded);
    }

    private void BindButton()
    {
        _button ??= GetComponent<Button>();
        if (_button == null) return;
        _button.onClick.RemoveListener(Toggle);
        _button.onClick.AddListener(Toggle);
    }

    private void SyncFromPanel()
    {
        if (_targetPanel == null) return;
        IsExpanded = _targetPanel.activeSelf;
        if (_labelText != null)
            _labelText.text = CollapsibleUI.BuildLabel(_label, IsExpanded);
    }
}

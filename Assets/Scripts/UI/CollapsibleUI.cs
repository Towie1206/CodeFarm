// ═══════════════════════════════════════════════════════════════
// CollapsibleUI.cs  –  Helper dùng chung: tạo tab nhỏ để đóng/mở
// 1 panel lớn. Dùng cho cả ObjectiveUI và TutorialManager để 2 UI
// này có hành vi + giao diện ĐỒNG BỘ với nhau.
// ═══════════════════════════════════════════════════════════════
// Cách hoạt động:
//   - Tạo 1 GameObject riêng (KHÔNG nằm trong panel chính) làm nút
//     bấm nhỏ, luôn hiển thị ở góc màn hình cố định.
//   - Bấm vào → SetActive(true/false) cho panel chính.
//   - Vì tab tách biệt hoàn toàn khỏi panel, nó KHÔNG BAO GIỜ bị ẩn
//     theo panel, nên luôn có chỗ để mở lại panel khi đã đóng.
// ═══════════════════════════════════════════════════════════════
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Holds the state of a collapsible panel so other runtime UI can close it
/// without leaving the tab label out of sync.
/// </summary>
public sealed class CollapsiblePanelToggle : MonoBehaviour
{
    private GameObject _targetPanel;
    private TMP_Text _labelText;
    private string _label;
    private System.Action<bool> _onVisibilityChanged;

    public bool IsExpanded { get; private set; }

    public void Configure(GameObject targetPanel, TMP_Text labelText, string label,
        System.Action<bool> onVisibilityChanged)
    {
        _targetPanel = targetPanel;
        _labelText = labelText;
        _label = label;
        _onVisibilityChanged = onVisibilityChanged;
    }

    public void Toggle() => SetExpanded(!IsExpanded);

    public void SetExpanded(bool expanded)
    {
        IsExpanded = expanded;
        if (_targetPanel != null) _targetPanel.SetActive(expanded);
        if (_labelText != null) _labelText.text = CollapsibleUI.BuildLabel(_label, expanded);
        _onVisibilityChanged?.Invoke(expanded);
    }
}

public static class CollapsibleUI
{
    /// <summary>
    /// Tạo tab đóng/mở cho 1 panel. Trả về Button để tùy biến thêm nếu cần.
    /// </summary>
    /// <param name="parent">Cha chứa tab (thường là root RectTransform của UI đó)</param>
    /// <param name="targetPanel">GameObject sẽ bị SetActive khi bấm tab</param>
    /// <param name="label">Nhãn hiển thị trên tab, vd "Mục tiêu"</param>
    /// <param name="startExpanded">true = panel hiện sẵn lúc đầu, false = ẩn sẵn</param>
    public static Button CreateToggleTab(
        Transform parent,
        GameObject targetPanel,
        string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size,
        Color color,
        bool startExpanded,
        System.Action<bool> onVisibilityChanged = null)
    {
        GameObject tabGO = new GameObject("ToggleTab_" + label, typeof(RectTransform));
        tabGO.transform.SetParent(parent, false);

        RectTransform rt = tabGO.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = tabGO.AddComponent<Image>();
        img.color = color;

        Button btn = tabGO.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock bc = btn.colors;
        bc.normalColor = color;
        bc.highlightedColor = color * 1.25f;
        bc.pressedColor = color * 0.75f;
        bc.fadeDuration = 0.1f;
        btn.colors = bc;

        GameObject txtGO = new GameObject("Label", typeof(RectTransform));
        txtGO.transform.SetParent(tabGO.transform, false);
        RectTransform txtRT = txtGO.GetComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = txtRT.offsetMax = Vector2.zero;

        TextMeshProUGUI txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.fontSize = 13;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        txt.fontStyle = FontStyles.Bold;
        UITheme.Apply(txt);

        CollapsiblePanelToggle toggle = tabGO.AddComponent<CollapsiblePanelToggle>();
        toggle.Configure(targetPanel, txt, label, onVisibilityChanged);
        btn.onClick.AddListener(toggle.Toggle);
        toggle.SetExpanded(startExpanded);

        return btn;
    }

    internal static string BuildLabel(string label, bool expanded)
        => expanded ? $"{label}  ▾" : $"{label}  ▸";
}

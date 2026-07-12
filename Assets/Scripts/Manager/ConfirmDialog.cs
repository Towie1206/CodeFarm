// ═══════════════════════════════════════════════════════════════
// ConfirmDialog.cs  –  Hộp thoại xác nhận dùng chung, dựng bằng code
// Dùng cho MỌI hành động không thể hoàn tác (xóa save, reset progress...)
// ═══════════════════════════════════════════════════════════════
// CÁCH DÙNG:
//   ConfirmDialog.Show(
//       transform,
//       "Xóa toàn bộ tiến trình?",
//       "Thao tác này không thể hoàn tác.",
//       onConfirm: () => { /* code xóa thật sự ở đây */ });
//
// Overlay tự hủy sau khi người dùng bấm Xác nhận HOẶC Hủy.
// onConfirm CHỈ được gọi khi bấm nút xác nhận (màu đỏ).
// ═══════════════════════════════════════════════════════════════
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class ConfirmDialog
{
    public static void Show(
        Transform requestingTransform,
        string title,
        string message,
        System.Action onConfirm,
        string confirmLabel = "Xóa hết",
        string cancelLabel = "Hủy")
    {
        // Tìm Canvas gốc để overlay LUÔN che kín toàn màn hình, bất kể
        // script gọi Show() đang nằm ở GameObject con nhỏ nào (vd: nút
        // Reset nằm trong 1 panel nhỏ, không phải full-screen).
        var canvas = requestingTransform.GetComponentInParent<Canvas>();
        Transform parent = canvas != null ? canvas.transform : requestingTransform;

        // ── Overlay tối, chặn click xuyên qua mọi UI phía sau ────
        var overlay = UIRect("ConfirmOverlay", parent);
        SetRT(overlay, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        overlay.transform.SetAsLastSibling();   // đảm bảo luôn nổi trên cùng

        var bg = overlay.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.75f);
        bg.raycastTarget = true;

        // ── Card ──────────────────────────────────────────────
        var card = UIRect("Card", overlay.transform);
        SetRT(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 230));
        card.AddComponent<Image>().color = new Color(0.10f, 0.11f, 0.16f, 0.98f);

        var vg = card.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(26, 26, 22, 22);
        vg.spacing = 14;
        vg.childControlHeight = false;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        // Icon cảnh báo + tiêu đề
        var titleTxt = AddTMP(card.transform, "⚠ " + title, 18);
        titleTxt.color = new Color(0.95f, 0.55f, 0.25f);
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.fontStyle = FontStyles.Bold;
        LE(titleTxt.gameObject, height: 30);

        // Nội dung cảnh báo
        var msgTxt = AddTMP(card.transform, message, 13);
        msgTxt.color = new Color(0.85f, 0.85f, 0.90f);
        msgTxt.alignment = TextAlignmentOptions.Center;
        msgTxt.enableWordWrapping = true;
        LE(msgTxt.gameObject, height: 84);

        // ── Hàng nút Hủy / Xác nhận ──────────────────────────────
        var btnRow = UIRect("BtnRow", card.transform);
        LE(btnRow, height: 46);
        var hg = btnRow.AddComponent<HorizontalLayoutGroup>();
        hg.spacing = 12;
        hg.childControlHeight = true;
        hg.childControlWidth = true;
        hg.childForceExpandHeight = true;
        hg.childForceExpandWidth = true;

        MakeButton(btnRow.transform, cancelLabel, new Color(0.28f, 0.30f, 0.36f),
            () => UnityEngine.Object.Destroy(overlay));

        MakeButton(btnRow.transform, confirmLabel, new Color(0.62f, 0.18f, 0.18f),
            () =>
            {
                onConfirm?.Invoke();
                UnityEngine.Object.Destroy(overlay);
            });
    }

    // ─────────────────────────────────────────────────────────────
    #region UI Factory

    private static GameObject UIRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void SetRT(GameObject go,
        Vector2 ancMin, Vector2 ancMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = ancMin;
        rt.anchorMax = ancMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static TMP_Text AddTMP(Transform parent, string text, int size)
    {
        var go = new GameObject("T", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        UITheme.Apply(t);
        return t;
    }

    private static void LE(GameObject go, float height)
    {
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
    }

    private static void Stretch(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = rt.anchoredPosition = Vector2.zero;
    }

    private static void MakeButton(Transform parent, string label, Color color, System.Action onClick)
    {
        var go = UIRect("Btn_" + label, parent);
        var img = go.AddComponent<Image>();
        img.color = color;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        var bc = btn.colors;
        bc.normalColor = color;
        bc.highlightedColor = color * 1.25f;
        bc.pressedColor = color * 0.75f;
        bc.fadeDuration = 0.1f;
        btn.colors = bc;

        btn.onClick.AddListener(() => onClick?.Invoke());

        var txt = AddTMP(go.transform, label, 14);
        Stretch(txt.gameObject);
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        txt.fontStyle = FontStyles.Bold;
    }

    #endregion
}
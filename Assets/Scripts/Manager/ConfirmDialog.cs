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
        bg.color = UITheme.WithAlpha(UITheme.Canvas, 0.88f);
        bg.raycastTarget = true;

        // ── Card ──────────────────────────────────────────────
        var card = UIRect("Card", overlay.transform);
        SetRT(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 244));
        card.AddComponent<Image>().color = UITheme.Panel;
        var cardBorder = card.AddComponent<Outline>();
        cardBorder.effectColor = UITheme.WithAlpha(UITheme.Danger, 0.64f);
        cardBorder.effectDistance = new Vector2(1f, -1f);

        var vg = card.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(26, 26, 22, 22);
        vg.spacing = 14;
        vg.childControlHeight = false;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        // Icon cảnh báo + tiêu đề
        var titleTxt = AddTMP(card.transform, "CONFIRM ACTION  ·  " + title, 18);
        UITheme.Apply(titleTxt, UITypeStyle.Heading);
        titleTxt.color = UITheme.Danger;
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.fontStyle = FontStyles.Bold;
        LE(titleTxt.gameObject, height: 30);

        // Nội dung cảnh báo
        var msgTxt = AddTMP(card.transform, message, 13);
        UITheme.Apply(msgTxt, UITypeStyle.Body);
        msgTxt.color = UITheme.TextPrimary;
        msgTxt.alignment = TextAlignmentOptions.Center;
        msgTxt.textWrappingMode = TextWrappingModes.Normal;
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

        MakeButton(btnRow.transform, cancelLabel, UITheme.Surface,
            () => UnityEngine.Object.Destroy(overlay));

        MakeButton(btnRow.transform, confirmLabel, UITheme.WithAlpha(UITheme.Danger, 0.78f),
            () =>
            {
                onConfirm?.Invoke();
                UnityEngine.Object.Destroy(overlay);
            });

        overlay.AddComponent<UIThemeMotion>().Prepare(card.GetComponent<RectTransform>());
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
        UITheme.Apply(t, UITypeStyle.Body);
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

        btn.onClick.AddListener(() => onClick?.Invoke());

        var txt = AddTMP(go.transform, label, 14);
        Stretch(txt.gameObject);
        txt.alignment = TextAlignmentOptions.Center;
        UITheme.StyleButton(btn, color, UITheme.TextPrimary);
    }

    #endregion
}

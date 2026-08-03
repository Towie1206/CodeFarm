// ═══════════════════════════════════════════════════════════════
// LevelSelectUI.cs  –  Màn hình chọn level
// v3 – FIX: bỏ GridLayoutGroup+ContentSizeFitter (gây content height=0
//      khi build UI hoàn toàn bằng code) → tự tính vị trí từng card
//      bằng tay, đảm bảo luôn hiển thị đúng ngay từ frame đầu tiên.
// ═══════════════════════════════════════════════════════════════
// SETUP:
//   1. Tạo scene "LevelSelect"
//   2. Thêm Canvas (Screen Space – Overlay) + EventSystem
//   3. Canvas → Create Empty → "LevelSelectUI"
//   4. Add Component → LevelSelectUI
//   Không cần gán reference gì thêm
// ═══════════════════════════════════════════════════════════════
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelSelectUI : MonoBehaviour
{
    private enum CardState { Completed, Current, Locked }

    private static readonly Dictionary<string, Color> ConceptColors =
        new Dictionary<string, Color>
    {
        { "SEQUENCE",     new Color(0.30f, 0.65f, 0.85f) },
        { "LOOP",         new Color(0.25f, 0.75f, 0.35f) },
        { "FUNCTION",     new Color(0.85f, 0.65f, 0.20f) },
        { "VARIABLE",     new Color(0.65f, 0.35f, 0.85f) },
        { "POLYMORPHISM", new Color(0.85f, 0.35f, 0.45f) },
        { "INHERITANCE",  new Color(0.35f, 0.55f, 0.90f) },
        { "OOP DESIGN",   new Color(0.90f, 0.55f, 0.20f) },
    };

    // ── Constants ─────────────────────────────────────────────────
    private const float HEADER_H = 72f;
    private const float FOOTER_H = 58f;
    private const float CARD_W = 320f;
    private const float CARD_H = 162f;
    private const int COLS = 2;
    private const float SPACING = 14f;
    private const float PAD_X = 24f;
    private const float PAD_Y = 20f;

    private Sprite _whiteSprite; // dùng cho progress/scroll nếu cần sau này

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        RectTransform rt = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        gameObject.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.10f);

        BuildHeader();
        BuildScrollGrid();
        BuildFooter();
    }

    // ─────────────────────────────────────────────────────────────
    #region Header

    private void BuildHeader()
    {
        GameObject h = UIRect("Header", transform);
        SetRT(h, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
            Vector2.zero, new Vector2(0, HEADER_H));

        h.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.13f);

        TMP_Text title = AddTMP(h.transform, "CodeFarm", 26,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(400, 30));
        title.color = new Color(0.95f, 0.88f, 0.30f);
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;

        TMP_Text sub = AddTMP(h.transform, "Lộ trình học lập trình bằng tự động hóa", 13,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -43), new Vector2(440, 18));
        sub.color = new Color(0.55f, 0.60f, 0.70f);
        sub.alignment = TextAlignmentOptions.Center;

        int completed = Mathf.Clamp(PlayerPrefs.GetInt("HighestLevel", 0), 0, LevelData.All.Count);
        TMP_Text progress = AddTMP(h.transform,
            $"TIẾN TRÌNH HỌC: {completed}/{LevelData.All.Count} BÀI", 10,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -61), new Vector2(360, 14));
        progress.color = new Color(0.40f, 0.78f, 0.65f);
        progress.alignment = TextAlignmentOptions.Center;

        // Nút Sandbox - luôn mở, không phụ thuộc tiến trình level,
        // đặt ở header (không lẫn vào grid các level có thứ tự/khóa)
        BuildSandboxButton(h.transform);
    }

    private void BuildSandboxButton(Transform parent)
    {
        // Sandbox giờ là phần thưởng sau khi xong toàn bộ curriculum, không
        // còn luôn mở như trước - xem LevelData.IsCurriculumComplete().
        int highest = PlayerPrefs.GetInt("HighestLevel", 0);
        bool unlocked = LevelData.IsCurriculumComplete(highest);
        bool editorShortcut = false;
#if UNITY_EDITOR
        // Fast testing/recording route: in the Unity Editor the existing
        // Sandbox header button bypasses curriculum gating. Player builds keep
        // the normal progression lock.
        editorShortcut = true;
        unlocked = true;
#endif

        GameObject go = UIRect("SandboxBtn", parent);
        SetRT(go, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
            new Vector2(-16, -16), new Vector2(150, 40));

        Image img = go.AddComponent<Image>();
        Color c = unlocked
            ? new Color(0.55f, 0.30f, 0.65f)   // tím - phân biệt hẳn với các level
            : new Color(0.20f, 0.20f, 0.24f);  // xám - locked, cùng tông với level card khoá
        img.color = c;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock bc = btn.colors;
        bc.normalColor = c;
        bc.highlightedColor = c * 1.25f;
        bc.pressedColor = c * 0.75f;
        bc.disabledColor = c;
        bc.fadeDuration = 0.1f;
        btn.colors = bc;
        btn.interactable = unlocked;
        if (unlocked)
            btn.onClick.AddListener(() => SceneLoader.Load("Sandbox"));

        TMP_Text txt = AddTMPInLayout(go.transform,
            editorShortcut ? "EDITOR SANDBOX" :
            (unlocked ? "🎨 Sandbox" : "🔒 Sandbox"), editorShortcut ? 12 : 14);
        Stretch(txt.gameObject);
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = unlocked ? Color.white : new Color(0.45f, 0.45f, 0.52f);
        txt.fontStyle = FontStyles.Bold;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Scroll + Grid (manual layout – không dùng GridLayoutGroup)

    private void BuildScrollGrid()
    {
        GameObject scrollGO = UIRect("ScrollView", transform);
        RectTransform scrollRT = scrollGO.GetComponent<RectTransform>();
        scrollRT.anchorMin = Vector2.zero;
        scrollRT.anchorMax = Vector2.one;
        // offsetMin/Max chính xác hơn sizeDelta cho stretch anchor:
        // chừa đúng HEADER_H phía trên, FOOTER_H phía dưới (không lệch tâm)
        scrollRT.offsetMin = new Vector2(0, FOOTER_H);
        scrollRT.offsetMax = new Vector2(0, -HEADER_H);

        ScrollRect scroll = scrollGO.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 45f;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true;
        scroll.decelerationRate = 0.13f;

        GameObject vp = UIRect("Viewport", scrollGO.transform);
        SetRT(vp, Vector2.zero, Vector2.one, new Vector2(0, 1), Vector2.zero, Vector2.zero);
        // QUAN TRỌNG: Unity's Mask component có bug nổi tiếng - nếu Image dùng để
        // mask có alpha = 0 (Color.clear), Unity KHÔNG tạo được stencil clip nào cả,
        // khiến MỌI THỨ bên trong mask biến mất hoàn toàn (dù chúng render đúng vị trí).
        // Fix: dùng alpha = 1 (opaque), rồi ẩn nó đi bằng showMaskGraphic = false.
        Image vpImg = vp.AddComponent<Image>();
        vpImg.color = Color.white;   // alpha PHẢI > 0
        vp.AddComponent<Mask>().showMaskGraphic = false;   // ẩn visual, giữ nguyên chức năng clip
        scroll.viewport = vp.GetComponent<RectTransform>();

        GameObject content = UIRect("Content", vp.transform);
        RectTransform crt = content.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 1f);
        crt.anchorMax = new Vector2(0.5f, 1f);
        crt.pivot = new Vector2(0.5f, 1f);

        int count = LevelData.All.Count;
        int rows = Mathf.CeilToInt(count / (float)COLS);

        // Tự tính kích thước content thay vì để ContentSizeFitter đoán
        // (ContentSizeFitter cần 1 frame layout pass để tính đúng,
        //  khi build UI bằng code có thể bị 0 ở frame đầu tiên)
        float contentW = PAD_X * 2 + COLS * CARD_W + (COLS - 1) * SPACING;
        float contentH = PAD_Y * 2 + rows * CARD_H + (rows - 1) * SPACING;
        crt.sizeDelta = new Vector2(contentW, contentH);
        crt.anchoredPosition = Vector2.zero;

        scroll.content = crt;

        int highest = PlayerPrefs.GetInt("HighestLevel", 0);

        for (int i = 0; i < count; i++)
        {
            LevelDef lvl = LevelData.All[i];

            CardState state;
            if (lvl.id < highest) state = CardState.Completed;
            else if (lvl.id == highest) state = CardState.Current;
            else state = CardState.Locked;

            int row = i / COLS;
            int col = i % COLS;
            // Vị trí tâm card, tính thủ công từ góc trên-trái của content
            float x = PAD_X + col * (CARD_W + SPACING) + CARD_W / 2f;
            float y = -(PAD_Y + row * (CARD_H + SPACING) + CARD_H / 2f);

            BuildCard(content.transform, lvl, state, new Vector2(x, y));
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Card

    private void BuildCard(Transform parent, LevelDef lvl, CardState state, Vector2 centerPos)
    {
        GameObject card = UIRect("Card_" + lvl.id, parent);
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0, 1);
        crt.anchorMax = new Vector2(0, 1);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.anchoredPosition = centerPos;
        crt.sizeDelta = new Vector2(CARD_W, CARD_H);

        Color bgColor = state == CardState.Locked
            ? new Color(0.10f, 0.10f, 0.14f)
            : new Color(0.13f, 0.14f, 0.20f);

        Image cardImg = card.AddComponent<Image>();
        cardImg.color = bgColor;

        if (state != CardState.Locked
            && ConceptColors.TryGetValue(lvl.conceptTag, out Color accent))
        {
            GameObject bar = UIRect("Accent", card.transform);
            SetRT(bar, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f),
                Vector2.zero, new Vector2(4, 0));
            bar.AddComponent<Image>().color = accent;
        }

        GameObject inner = UIRect("Inner", card.transform);
        SetRT(inner, Vector2.zero, Vector2.one, new Vector2(0, 0.5f),
            new Vector2(6, 0), new Vector2(-12, 0));

        VerticalLayoutGroup vg = inner.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(6, 4, 10, 8);
        vg.spacing = 4;
        vg.childControlHeight = false;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        if (state == CardState.Locked)
            BuildLockedContent(inner.transform);
        else
            BuildUnlockedContent(inner.transform, lvl, state);

        if (state != CardState.Locked)
        {
            Button btn = card.AddComponent<Button>();
            btn.targetGraphic = cardImg;

            ColorBlock bc = btn.colors;
            bc.normalColor = bgColor;
            bc.highlightedColor = bgColor * 1.18f;
            bc.pressedColor = bgColor * 0.88f;
            bc.fadeDuration = 0.08f;
            btn.colors = bc;

            string scene = lvl.sceneName;
            int id = lvl.id;
            btn.onClick.AddListener(() =>
            {
                LevelManager.SelectedLevelId = id;
                SceneLoader.Load(scene);
            });
        }
    }

    private void BuildLockedContent(Transform parent)
    {
        TMP_Text icon = AddTMPInLayout(parent, "🔒", 22);
        icon.alignment = TextAlignmentOptions.Center;
        icon.color = new Color(0.32f, 0.32f, 0.40f);
        LE(icon.gameObject, height: 34);

        TMP_Text msg = AddTMPInLayout(parent, "Hoàn thành level trước\nđể mở khóa", 10);
        msg.color = new Color(0.35f, 0.35f, 0.43f);
        msg.alignment = TextAlignmentOptions.Center;
        LE(msg.gameObject, height: 34);
    }

    private void BuildUnlockedContent(Transform parent, LevelDef lvl, CardState state)
    {
        GameObject badgeRow = UIRect("BadgeRow", parent);
        LE(badgeRow, height: 17);

        HorizontalLayoutGroup hg = badgeRow.AddComponent<HorizontalLayoutGroup>();
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        Color tagColor;
        if (!ConceptColors.TryGetValue(lvl.conceptTag, out tagColor))
            tagColor = Color.gray;

        TMP_Text badge = AddTMPInLayout(badgeRow.transform, lvl.conceptTag, 9);
        badge.color = tagColor;
        LE(badge.gameObject, width: 110);

        string statusLabel = state == CardState.Completed ? "✓ Hoàn thành" : "▶ Tiếp theo";
        Color statusColor = state == CardState.Completed
            ? new Color(0.30f, 0.80f, 0.30f)
            : new Color(0.95f, 0.85f, 0.20f);

        TMP_Text status = AddTMPInLayout(badgeRow.transform, statusLabel, 9);
        status.color = statusColor;
        status.alignment = TextAlignmentOptions.Right;
        status.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        TMP_Text titleTxt = AddTMPInLayout(parent, $"Bài {lvl.id + 1}  {lvl.title}", 15);
        titleTxt.color = Color.white;
        titleTxt.fontStyle = FontStyles.Bold;
        LE(titleTxt.gameObject, height: 22);

        TMP_Text subTxt = AddTMPInLayout(parent, lvl.subtitle, 11);
        subTxt.color = new Color(0.52f, 0.58f, 0.72f);
        LE(subTxt.gameObject, height: 15);

        if (lvl.objectives != null && lvl.objectives.Count > 0)
        {
            TMP_Text objTxt = AddTMPInLayout(parent, "◆ " + lvl.objectives[0].description, 10);
            objTxt.color = new Color(0.45f, 0.70f, 0.45f);
            LE(objTxt.gameObject, height: 14);
        }

        if (lvl.timeLimit > 0)
        {
            TMP_Text timeTxt = AddTMPInLayout(parent, $"⏱ {lvl.timeLimit}s giới hạn", 10);
            timeTxt.color = new Color(0.90f, 0.60f, 0.20f);
            LE(timeTxt.gameObject, height: 14);
        }

        GameObject btnGO = UIRect("PlayBtn", parent);
        LE(btnGO, height: 30);

        Color btnColor = state == CardState.Completed
            ? new Color(0.22f, 0.35f, 0.58f)
            : new Color(0.18f, 0.52f, 0.18f);

        Image btnImg = btnGO.AddComponent<Image>();
        btnImg.color = btnColor;
        Button btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = btnImg;

        ColorBlock bc = btn.colors;
        bc.normalColor = btnColor;
        bc.highlightedColor = btnColor * 1.30f;
        bc.pressedColor = btnColor * 0.75f;
        bc.fadeDuration = 0.1f;
        btn.colors = bc;

        string label = state == CardState.Completed ? "Chơi lại" : "Chơi →";
        TMP_Text btnTxt = AddTMPInLayout(btnGO.transform, label, 12);
        Stretch(btnTxt.gameObject);
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.color = Color.white;
        btnTxt.fontStyle = FontStyles.Bold;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Footer

    private void BuildFooter()
    {
        GameObject footer = UIRect("Footer", transform);
        SetRT(footer, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
            Vector2.zero, new Vector2(0, FOOTER_H));

        footer.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.13f);

        HorizontalLayoutGroup hg = footer.AddComponent<HorizontalLayoutGroup>();
        hg.padding = new RectOffset(20, 20, 12, 12);
        hg.spacing = 12;
        hg.childAlignment = TextAnchor.MiddleLeft;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        MakeBtn(footer.transform, "← Menu Chính",
            new Color(0.22f, 0.28f, 0.42f), () => SceneLoader.Load("MainMenu"), 148);

        UIRect("Sp", footer.transform).AddComponent<LayoutElement>().flexibleWidth = 1;

        MakeBtn(footer.transform, "Reset Progress",
            new Color(0.40f, 0.18f, 0.18f), OnReset, 148);
    }

    private void OnReset()
    {
        ConfirmDialog.Show(
            transform,
            "Xóa toàn bộ tiến trình?",
            "Thao tác này sẽ xóa TẤT CẢ tiến trình học tập, tài nguyên đã " +
            "thu thập (Hay, Wood, Carrot...) và các mốc mở khóa Research. " +
            "KHÔNG THỂ hoàn tác.",
            onConfirm: () =>
            {
                PlayerPrefs.DeleteKey("HighestLevel");
                PlayerPrefs.DeleteKey("CF_TutorialDone");
                PlayerPrefs.DeleteKey("CF_HasPlayed");
                // FIX: bản cũ quên xóa save chính (Hay/Wood/Unlock/Grid) -
                // bấm Reset xong quay lại vẫn còn nguyên tài nguyên cũ.
                PlayerPrefs.DeleteKey("CodeFarm_Save_v1");
                PlayerPrefs.Save();
                SceneLoader.Load("LevelSelect");
            });
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region UI Factory

    private static GameObject UIRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void SetRT(GameObject go,
        Vector2 ancMin, Vector2 ancMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = ancMin;
        rt.anchorMax = ancMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    /// <summary>Text dùng trong VerticalLayoutGroup (auto width/height).</summary>
    private static TMP_Text AddTMPInLayout(Transform parent, string text, int size)
    {
        GameObject go = new GameObject("T", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        UITheme.Apply(t);
        return t;
    }

    /// <summary>Text với vị trí/size thủ công (anchored cố định, không layout).</summary>
    private static TMP_Text AddTMP(Transform parent, string text, int size,
        Vector2 ancMin, Vector2 ancMax, Vector2 pos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject("T", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        SetRT(go, ancMin, ancMax, new Vector2(0.5f, 0.5f), pos, sizeDelta);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        UITheme.Apply(t);
        return t;
    }

    private static void LE(GameObject go, float width = -1, float height = -1)
    {
        LayoutElement le = go.AddComponent<LayoutElement>();
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
    }

    private static void Stretch(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = rt.anchoredPosition = Vector2.zero;
    }

    private static void MakeBtn(Transform parent, string label, Color color,
        UnityEngine.Events.UnityAction onClick, float width)
    {
        GameObject go = UIRect("Btn", parent);
        LE(go, width: width);
        Image img = go.AddComponent<Image>();
        img.color = color;
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        ColorBlock bc = btn.colors;
        bc.normalColor = color;
        bc.highlightedColor = color * 1.25f;
        bc.pressedColor = color * 0.75f;
        bc.fadeDuration = 0.1f;
        btn.colors = bc;

        TMP_Text txt = AddTMPInLayout(go.transform, label, 13);
        Stretch(txt.gameObject);
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        txt.fontStyle = FontStyles.Bold;
    }

    #endregion
}

// ═══════════════════════════════════════════════════════════════
// ResearchUI.cs  –  Research/Unlock panel tự tạo UI bằng code
// ═══════════════════════════════════════════════════════════════
// SETUP (không cần prefab):
//   1. Hierarchy → chọn Canvas → Create Empty → đặt tên "ResearchUI"
//   2. Add Component → ResearchUI
//   3. Inspector: kéo UnlockSystem GO vào "Unlocks", InventorySystem GO vào "Inventory"
//   4. Play → bấm nút "Research" góc trên phải màn hình
// ═══════════════════════════════════════════════════════════════
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ── 1 dòng trong danh mục Research: unlock nào, tên hiển thị, mô tả ─────
public class ResearchCatalogEntry
{
    public UnlockType type;
    public string label;
    public string desc;

    public ResearchCatalogEntry(UnlockType type, string label, string desc)
    {
        this.type = type;
        this.label = label;
        this.desc = desc;
    }
}

public class ResearchUI : MonoBehaviour
{
    // ── References (kéo vào Inspector) ───────────────────────────
    [Header("Assign in Inspector")]
    public UnlockSystem unlocks;
    public InventorySystem inventory;

    // ── Catalog: danh sách unlock hiện trong panel ───────────────
    private static readonly ResearchCatalogEntry[] Catalog = new ResearchCatalogEntry[]
    {
        new ResearchCatalogEntry(UnlockType.Speed,      "Speed",       "Drone nhanh hơn 20%/lv (max lv5)" ),
        new ResearchCatalogEntry(UnlockType.Expand,     "Expand Map",  "Thêm 1 hàng/cột cho farm (N×N)"     ),
        new ResearchCatalogEntry(UnlockType.Costs,      "Costs",       "get_cost() cho trade / seed / research"),
        new ResearchCatalogEntry(UnlockType.Watering,   "Watering",    "Tank Water / 10s (mỗi lv x2)"        ),
        new ResearchCatalogEntry(UnlockType.Fertilizer, "Fertilizer",  "Tank / 10s + 50% yield -> Weird"     ),
        new ResearchCatalogEntry(UnlockType.Drones,     "Workers",     "+1 worker slot cho spawn_drone()"    ),
        new ResearchCatalogEntry(UnlockType.Mazes,      "Mazes",       "WeirdSubstance + Bush -> Gold maze"  ),
        new ResearchCatalogEntry(UnlockType.Dinosaurs,  "Dinosaurs",   "DinosaurHat: Apple tail -> Bone²"    ),
        new ResearchCatalogEntry(UnlockType.Polyculture,"Polyculture", "get_companion() + 10x yield"         ),
        new ResearchCatalogEntry(UnlockType.Trees,      "Trees",       "Tăng năng suất Wood từ Tree"       ),
        new ResearchCatalogEntry(UnlockType.Carrots,    "Carrots",     "Mở khóa Carrot + tăng năng suất"  ),
        new ResearchCatalogEntry(UnlockType.Sunflowers, "Sunflowers",  "10+ largest Petals -> 8 Power"    ),
        new ResearchCatalogEntry(UnlockType.Pumpkins,   "Pumpkins",    "Trồng vuông đầy → mega yield"      ),
        new ResearchCatalogEntry(UnlockType.Cactus,     "Cactus",      "measure + swap → chain harvest"   ),
    };

    // ── Row runtime data ─────────────────────────────────────────
    private class Row
    {
        public UnlockType type;
        public TMP_Text nameText;
        public TMP_Text lvlText;
        public TMP_Text costText;
        public Button btn;
        public Image btnImg;
    }
    private readonly List<Row> _rows = new List<Row>();

    // ── Panel state ──────────────────────────────────────────────
    private GameObject _panel;
    private TMP_Text _lessonGuide;
    private bool _open;

    // Lưu delegate để unsubscribe đúng cách (không bị memory leak)
    private Action<ItemType, float> _invDelegate;
    private Action<UnlockType, int> _unlockDelegate;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // Đặt RectTransform của object này thành full-canvas overlay
        RectTransform rt = gameObject.GetComponent<RectTransform>();
        if (rt == null) rt = gameObject.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        BuildUI();

        // Subscribe inventory change → refresh panel khi đang mở
        if (inventory != null)
        {
            _invDelegate = (_, __) => { if (_open) RefreshRows(); };
            inventory.OnItemChanged += _invDelegate;
        }

        if (unlocks != null)
        {
            _unlockDelegate = (_, __) => { if (_open) RefreshRows(); };
            unlocks.OnUnlockChanged += _unlockDelegate;
        }
    }

    private void OnDestroy()
    {
        if (inventory != null && _invDelegate != null)
            inventory.OnItemChanged -= _invDelegate;
        if (unlocks != null && _unlockDelegate != null)
            unlocks.OnUnlockChanged -= _unlockDelegate;
    }

    // ─────────────────────────────────────────────────────────────
    #region Build UI

    private void BuildUI()
    {
        bool isSandbox = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Sandbox";

        // ── Toggle button (top-right) ─────────────────────────
        GameObject togGO = UIRect("ResearchBtn", transform);
        SetRT(togGO,
            ancMin: new Vector2(1, 1), ancMax: new Vector2(1, 1),
            pivot: new Vector2(1, 1),
            pos: new Vector2(-10, -10),
            size: new Vector2(115, 34));

        Image togImg = togGO.AddComponent<Image>();
        togImg.color = new Color(0.18f, 0.42f, 0.82f);

        Button togBtn = togGO.AddComponent<Button>();
        togBtn.targetGraphic = togImg;
        ColorBlock togColors = togBtn.colors;
        togColors.highlightedColor = new Color(0.28f, 0.55f, 0.95f);
        togColors.pressedColor = new Color(0.12f, 0.30f, 0.65f);
        togBtn.colors = togColors;
        togBtn.onClick.AddListener(Toggle);

        TMP_Text togTxt = MakeTMP(togGO.transform, "Research", 14);
        Stretch(togTxt.gameObject);
        togTxt.alignment = TextAlignmentOptions.Center;
        togTxt.color = Color.white;

        // ── Main panel ────────────────────────────────────────
        _panel = UIRect("ResearchPanel", transform);
        SetRT(_panel,
            ancMin: new Vector2(1, 1), ancMax: new Vector2(1, 1),
            pivot: new Vector2(1, 1),
            pos: new Vector2(-0, -10),
            size: isSandbox ? new Vector2(780, 430) : new Vector2(780, 0));

        _panel.AddComponent<Image>().color = new Color(0.07f, 0.08f, 0.12f, 0.97f);

        // ContentSizeFitter → panel tự co giãn chiều dọc theo số rows
        Transform contentParent;
        RectTransform layoutRoot;
        ScrollRect sandboxScroll = null;
        if (isSandbox)
        {
            GameObject viewport = UIRect("ResearchViewport", _panel.transform);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(8, 8);
            viewportRect.offsetMax = new Vector2(-8, -8);
            Image viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = Color.white;
            Mask viewportMask = viewport.AddComponent<Mask>();
            viewportMask.showMaskGraphic = false;

            GameObject content = UIRect("ResearchContent", viewport.transform);
            layoutRoot = content.GetComponent<RectTransform>();
            layoutRoot.anchorMin = new Vector2(0, 1);
            layoutRoot.anchorMax = new Vector2(1, 1);
            layoutRoot.pivot = new Vector2(0.5f, 1);
            layoutRoot.anchoredPosition = Vector2.zero;
            layoutRoot.sizeDelta = Vector2.zero;
            contentParent = content.transform;

            ContentSizeFitter contentFitter = content.AddComponent<ContentSizeFitter>();
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            VerticalLayoutGroup contentLayout = content.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 4;
            contentLayout.childControlHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandHeight = false;
            contentLayout.childForceExpandWidth = true;

            sandboxScroll = _panel.AddComponent<ScrollRect>();
            sandboxScroll.viewport = viewportRect;
            sandboxScroll.content = layoutRoot;
            sandboxScroll.horizontal = false;
            sandboxScroll.vertical = true;
            sandboxScroll.scrollSensitivity = 35f;
            sandboxScroll.movementType = ScrollRect.MovementType.Clamped;
        }
        else
        {
            contentParent = _panel.transform;
            layoutRoot = _panel.GetComponent<RectTransform>();

            ContentSizeFitter csf = _panel.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            VerticalLayoutGroup vg = _panel.AddComponent<VerticalLayoutGroup>();
            vg.padding = new RectOffset(8, 8, 8, 8);
            vg.spacing = 4;
            vg.childControlHeight = true;
            vg.childControlWidth = true;
            vg.childForceExpandHeight = false;
            vg.childForceExpandWidth = true;
        }

        // Title
        TMP_Text title = MakeTMP(contentParent, "— RESEARCH —", 15);
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(1f, 0.85f, 0.25f);
        LE(title.gameObject, height: 26);

        GameObject guideBox = UIRect("LessonResearchGuide", contentParent);
        guideBox.AddComponent<Image>().color = new Color(0.12f, 0.16f, 0.23f);
        LE(guideBox, height: 38);
        _lessonGuide = MakeTMP(guideBox.transform, "", 10);
        _lessonGuide.color = new Color(0.92f, 0.80f, 0.35f);
        _lessonGuide.textWrappingMode = TextWrappingModes.Normal;
        Stretch(_lessonGuide.gameObject);
        _lessonGuide.rectTransform.offsetMin = new Vector2(7, 4);
        _lessonGuide.rectTransform.offsetMax = new Vector2(-7, -4);

        // Header
        BuildHeaderRow(contentParent);

        // Rows
        foreach (ResearchCatalogEntry entry in Catalog)
        {
            // Multi-drone progression belongs to the post-curriculum Sandbox;
            // campaign levels retain their intentional single-drone lessons.
            if ((entry.type == UnlockType.Drones || entry.type == UnlockType.Mazes) && !isSandbox) continue;
            // The campaign is a focused learning path. Keep optional Sandbox
            // upgrades out of this panel so a beginner sees the five crop
            // technologies that can actually be required by Levels 2–5.
            if (!isSandbox && !IsCampaignResearch(entry.type)) continue;
            BuildRow(contentParent, entry.type, entry.label);
        }

        BuildCloseButton();

        // Ep Unity tinh lai layout ngay - tranh bug hien sai kich thuoc
        // o frame dau khi build nhieu LayoutGroup long nhau bang code.
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot);
        if (sandboxScroll != null) sandboxScroll.verticalNormalizedPosition = 1f;

        _panel.SetActive(false);
    }

    private void BuildCloseButton()
    {
        GameObject closeObject = UIRect("ResearchCloseButton", _panel.transform);
        SetRT(closeObject,
            ancMin: new Vector2(1, 1), ancMax: new Vector2(1, 1),
            pivot: new Vector2(1, 1),
            pos: new Vector2(-8, -8),
            size: new Vector2(30, 30));

        // Campaign Research uses a VerticalLayoutGroup directly on the panel.
        // Ignore that layout so this stays over the top-right corner without
        // changing any dimensions the user configured.
        LayoutElement closeLayout = closeObject.AddComponent<LayoutElement>();
        closeLayout.ignoreLayout = true;

        Image closeImage = closeObject.AddComponent<Image>();
        closeImage.color = new Color(0.62f, 0.16f, 0.18f, 0.96f);

        Button closeButton = closeObject.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        ColorBlock colors = closeButton.colors;
        colors.normalColor = closeImage.color;
        colors.highlightedColor = new Color(0.82f, 0.22f, 0.24f, 1f);
        colors.pressedColor = new Color(0.42f, 0.10f, 0.12f, 1f);
        colors.fadeDuration = 0.08f;
        closeButton.colors = colors;
        closeButton.onClick.AddListener(ClosePanel);

        TMP_Text closeText = MakeTMP(closeObject.transform, "X", 14);
        Stretch(closeText.gameObject);
        closeText.alignment = TextAlignmentOptions.Center;
        closeText.color = Color.white;
        closeText.fontStyle = FontStyles.Bold;
    }

    private void BuildHeaderRow(Transform parent)
    {
        GameObject hGO = UIRect("Header", parent);
        hGO.AddComponent<Image>().color = new Color(0.05f, 0.06f, 0.10f);
        LE(hGO, height: 20);

        HorizontalLayoutGroup hg = hGO.AddComponent<HorizontalLayoutGroup>();
        hg.padding = new RectOffset(6, 6, 2, 2);
        hg.spacing = 5;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        Color hc = new Color(0.55f, 0.55f, 0.65f);
        TMP_Text h1 = MakeTMP(hGO.transform, "Name", 10); LE(h1.gameObject, width: 92); h1.color = hc;
        TMP_Text h2 = MakeTMP(hGO.transform, "Lv", 10); LE(h2.gameObject, width: 28); h2.color = hc; h2.alignment = TextAlignmentOptions.Center;
        TMP_Text h3 = MakeTMP(hGO.transform, "Cost", 10); h3.color = hc;
        h3.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        TMP_Text h4 = MakeTMP(hGO.transform, "Buy", 10); LE(h4.gameObject, width: 58); h4.color = hc; h4.alignment = TextAlignmentOptions.Center;
    }

    private void BuildRow(Transform parent, UnlockType type, string label)
    {
        GameObject rowGO = UIRect("Row_" + type, parent);
        rowGO.AddComponent<Image>().color = new Color(0.12f, 0.13f, 0.18f);
        LE(rowGO, height: 36);

        HorizontalLayoutGroup hg = rowGO.AddComponent<HorizontalLayoutGroup>();
        hg.padding = new RectOffset(6, 6, 3, 3);
        hg.spacing = 5;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        // Name
        TMP_Text nameTxt = MakeTMP(rowGO.transform, label, 13);
        nameTxt.color = Color.white;
        LE(nameTxt.gameObject, width: 92);

        // Level
        TMP_Text lvlTxt = MakeTMP(rowGO.transform, "Lv0", 12);
        lvlTxt.color = new Color(0.5f, 0.9f, 0.5f);
        lvlTxt.alignment = TextAlignmentOptions.Center;
        LE(lvlTxt.gameObject, width: 28);

        // Cost (flexible – chiếm phần còn lại)
        TMP_Text costTxt = MakeTMP(rowGO.transform, "...", 11);
        costTxt.color = new Color(0.85f, 0.85f, 0.6f);
        costTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        // Unlock button
        GameObject btnGO = UIRect("Btn", rowGO.transform);
        LE(btnGO, width: 58);

        Image btnImg = btnGO.AddComponent<Image>();
        Button btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = btnImg;

        TMP_Text btnTxt = MakeTMP(btnGO.transform, "Unlock", 12);
        Stretch(btnTxt.gameObject);
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.color = Color.white;

        // Capture type để lambda không bị stale
        UnlockType cap = type;
        btn.onClick.AddListener(() =>
        {
            if (unlocks.TryUnlock(cap))
                RefreshRows();
        });

        _rows.Add(new Row
        {
            type = type,
            nameText = nameTxt,
            lvlText = lvlTxt,
            costText = costTxt,
            btn = btn,
            btnImg = btnImg
        });
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    private void Toggle()
    {
        _open = !_open;
        _panel.SetActive(_open);
        if (_open)
        {
            UnityEngine.Object.FindAnyObjectByType<ObjectiveUI>()?.ClosePanel();
            RefreshRows();
        }
    }

    /// <summary>Closes Research when the lesson panel is opened.</summary>
    public void ClosePanel()
    {
        _open = false;
        if (_panel != null) _panel.SetActive(false);
    }

    private void RefreshRows()
    {
        if (unlocks == null || inventory == null) return;

        RefreshLessonGuide();

        foreach (Row r in _rows)
        {
            int lv = unlocks.NumUnlocked(r.type);
            List<ItemStack> cost = unlocks.GetCost(r.type);
            GameManager manager = GameManager.Instance;
            bool expandBlocked = r.type == UnlockType.Expand && manager != null &&
                (manager.GetWorldSize() >= manager.maxWorldSize ||
                 (manager.mazeManager != null && manager.mazeManager.IsActive));
            bool max = cost == null || expandBlocked;
            bool can = !max && inventory.HasEnough(cost);

            r.lvlText.text = max ? "MAX" : $"Lv {lv}";
            r.costText.text = max ? "—" : CostStr(cost);

            r.btn.interactable = can && !max;

            bool required = IsRequiredForCurrentLesson(r.type);
            r.nameText.color = required
                ? new Color(1f, 0.85f, 0.30f)
                : Color.white;

            // Màu button: xanh = đủ tiền, đỏ = thiếu, xám = maxed
            Color normal;
            if (max) normal = new Color(.35f, .35f, .35f);
            else if (can) normal = new Color(.18f, .58f, .18f);
            else normal = new Color(.55f, .15f, .15f);

            Color highlighted;
            if (max) highlighted = normal;
            else if (can) highlighted = new Color(.25f, .72f, .25f);
            else highlighted = new Color(.65f, .22f, .22f);

            ColorBlock bc = r.btn.colors;
            bc.normalColor = normal;
            bc.highlightedColor = highlighted;
            bc.disabledColor = new Color(.3f, .3f, .3f, .6f);
            r.btn.colors = bc;
        }
    }

    private static bool IsCampaignResearch(UnlockType type)
    {
        switch (type)
        {
            case UnlockType.Trees:
            case UnlockType.Carrots:
            case UnlockType.Sunflowers:
            case UnlockType.Pumpkins:
            case UnlockType.Cactus:
                return true;
            default:
                return false;
        }
    }

    private static bool IsRequiredForCurrentLesson(UnlockType type)
    {
        LevelDef level = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : null;
        if (level == null || level.objectives == null) return false;

        foreach (Objective objective in level.objectives)
        {
            if (objective.type == ObjectiveType.ResearchUnlock &&
                !objective.completed && objective.targetUnlock == type)
                return true;
        }
        return false;
    }

    private void RefreshLessonGuide()
    {
        if (_lessonGuide == null) return;

        LevelDef level = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : null;
        if (level == null || level.objectives == null)
        {
            _lessonGuide.text = "MỞ KHÓA CÂY MỚI KHI BẠN ĐỦ TÀI NGUYÊN";
            return;
        }

        var required = new List<string>();
        foreach (Objective objective in level.objectives)
        {
            if (objective.type == ObjectiveType.ResearchUnlock && !objective.completed)
                required.Add(objective.targetUnlock.ToString());
        }

        _lessonGuide.text = required.Count == 0
            ? "BÀI NÀY KHÔNG BẮT BUỘC MỞ RESEARCH MỚI"
            : "BÀI NÀY CẦN: " + string.Join(" + ", required);
    }

    // ── Helpers ──────────────────────────────────────────────────
    private static string CostStr(List<ItemStack> costs)
    {
        if (costs == null || costs.Count == 0) return "Free";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < costs.Count; i++)
        {
            if (i > 0) sb.Append(" + ");
            sb.Append($"{(int)costs[i].amount} {costs[i].item}");
        }
        return sb.ToString();
    }

    // ── UI factory ────────────────────────────────────────────────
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

    private static void Stretch(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = rt.anchoredPosition = Vector2.zero;
    }

    private static TMP_Text MakeTMP(Transform parent, string text, int size)
    {
        GameObject go = new GameObject("Txt", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        UITheme.Apply(tmp);   // dung font tuy chinh neu da gan trong UITheme
        return tmp;
    }

    private static void LE(GameObject go, float width = -1, float height = -1)
    {
        LayoutElement le = go.AddComponent<LayoutElement>();
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
    }
}

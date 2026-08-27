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
        new ResearchCatalogEntry(UnlockType.Speed,      "Speed",       "Drone nhanh hơn 20%/lv (max lv6)" ),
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
        public TMP_Text buttonText;
        public Button btn;
        public Image btnImg;
    }
    private readonly List<Row> _rows = new List<Row>();

    // ── Panel state ──────────────────────────────────────────────
    [Header("Authored Research UI (editable in Hierarchy)")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private GameObject _toggleButtonRoot;
    [SerializeField] private TMP_Text _lessonGuide;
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

    [ContextMenu("Authoring/Build Research UI Hierarchy")]
    public void BuildAuthoredHierarchy()
    {
        if (Application.isPlaying) return;
        RectTransform rt = gameObject.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
        BuildUI();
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
        if (_panel == null)
        {
            Transform existingPanel = transform.Find("ResearchPanel");
            if (existingPanel != null) _panel = existingPanel.gameObject;
        }
        if (_toggleButtonRoot == null)
        {
            Transform existingToggle = FindDeepChild(transform.root, "ResearchTool") ??
                transform.Find("ResearchBtn");
            if (existingToggle != null) _toggleButtonRoot = existingToggle.gameObject;
        }
        if (_panel != null && _toggleButtonRoot != null)
        {
            BindAuthoredUI();
            return;
        }

        bool isSandbox = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Sandbox";

        // ── Toggle button (top-right) ─────────────────────────
        GameObject togGO = UIRect("ResearchBtn", transform);
        _toggleButtonRoot = togGO;
        SetRT(togGO,
            ancMin: new Vector2(1, 1), ancMax: new Vector2(1, 1),
            pivot: new Vector2(1, 1),
            pos: new Vector2(-10, -10),
            size: new Vector2(115, 34));

        Image togImg = togGO.AddComponent<Image>();
        togImg.color = UITheme.Surface;

        Button togBtn = togGO.AddComponent<Button>();
        togBtn.targetGraphic = togImg;
        togBtn.onClick.AddListener(Toggle);

        TMP_Text togTxt = MakeTMP(togGO.transform, "RESEARCH", 11);
        Stretch(togTxt.gameObject);
        togTxt.alignment = TextAlignmentOptions.Center;
        UITheme.StyleFlatButton(togBtn, UITheme.CodeWindowControl, UITheme.CodeWindowTitle);

        // ── Main panel ────────────────────────────────────────
        _panel = UIRect("ResearchPanel", transform);
        SetRT(_panel,
            ancMin: new Vector2(1, 1), ancMax: new Vector2(1, 1),
            pivot: new Vector2(1, 1),
            pos: new Vector2(0, -10),
            size: isSandbox ? new Vector2(780, 430) : new Vector2(780, 0));

        _panel.AddComponent<Image>().color = UITheme.Panel;
        Outline panelBorder = _panel.AddComponent<Outline>();
        panelBorder.effectColor = UITheme.Border;
        panelBorder.effectDistance = new Vector2(1f, -1f);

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
            viewportRect.offsetMin = new Vector2(12, 12);
            viewportRect.offsetMax = new Vector2(-12, -12);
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
            contentLayout.spacing = UITheme.SpaceSm;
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
            vg.padding = new RectOffset(12, 12, 12, 12);
            vg.spacing = UITheme.SpaceSm;
            vg.childControlHeight = true;
            vg.childControlWidth = true;
            vg.childForceExpandHeight = false;
            vg.childForceExpandWidth = true;
        }

        // Title
        TMP_Text title = MakeTMP(contentParent, "RESEARCH / FARM SYSTEMS", 16);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.color = UITheme.TextPrimary;
        title.fontStyle = FontStyles.Bold;
        LE(title.gameObject, height: 28);

        GameObject guideBox = UIRect("LessonResearchGuide", contentParent);
        guideBox.AddComponent<Image>().color = UITheme.WithAlpha(UITheme.MysteryAmber, 0.08f);
        LE(guideBox, height: 42);
        _lessonGuide = MakeTMP(guideBox.transform, "", 10);
        _lessonGuide.gameObject.name = "LessonGuideText";
        _lessonGuide.color = UITheme.MysteryAmber;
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

    private void BindAuthoredUI()
    {
        _lessonGuide ??= FindDeepChild(_panel.transform, "LessonGuideText")?.GetComponent<TMP_Text>();

        Button toggleButton = _toggleButtonRoot.GetComponent<Button>();
        if (toggleButton != null)
        {
            toggleButton.onClick.RemoveAllListeners();
            toggleButton.onClick.AddListener(Toggle);
        }

        Transform close = FindDeepChild(_panel.transform, "ResearchCloseButton");
        Button closeButton = close != null ? close.GetComponent<Button>() : null;
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePanel);
        }

        _rows.Clear();
        Transform[] transforms = _panel.GetComponentsInChildren<Transform>(true);
        foreach (Transform rowTransform in transforms)
        {
            if (!rowTransform.name.StartsWith("Row_", StringComparison.Ordinal)) continue;
            if (!Enum.TryParse(rowTransform.name.Substring("Row_".Length), out UnlockType type)) continue;

            TMP_Text nameText = FindDeepChild(rowTransform, "SystemName")?.GetComponent<TMP_Text>();
            TMP_Text levelText = FindDeepChild(rowTransform, "Level")?.GetComponent<TMP_Text>();
            TMP_Text costText = FindDeepChild(rowTransform, "Cost")?.GetComponent<TMP_Text>();
            Transform buttonTransform = rowTransform.Find("Btn");
            Button button = buttonTransform != null ? buttonTransform.GetComponent<Button>() : null;
            TMP_Text actionText = buttonTransform != null
                ? FindDeepChild(buttonTransform, "ActionLabel")?.GetComponent<TMP_Text>()
                : null;
            Image buttonImage = buttonTransform != null ? buttonTransform.GetComponent<Image>() : null;
            if (nameText == null || levelText == null || costText == null ||
                button == null || actionText == null || buttonImage == null)
                continue;

            UnlockType captured = type;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                if (unlocks != null && unlocks.TryUnlock(captured)) RefreshRows();
            });
            _rows.Add(new Row
            {
                type = type,
                nameText = nameText,
                lvlText = levelText,
                costText = costText,
                buttonText = actionText,
                btn = button,
                btnImg = buttonImage
            });
        }

        _open = false;
        _panel.SetActive(false);
    }

    private void BuildCloseButton()
    {
        GameObject closeObject = UIRect("ResearchCloseButton", _panel.transform);
        SetRT(closeObject,
            ancMin: new Vector2(1, 1), ancMax: new Vector2(1, 1),
            pivot: new Vector2(1, 1),
            pos: new Vector2(-8, -8),
            size: new Vector2(28, 28));

        // Campaign Research uses a VerticalLayoutGroup directly on the panel.
        // Ignore that layout so this stays over the top-right corner without
        // changing any dimensions the user configured.
        LayoutElement closeLayout = closeObject.AddComponent<LayoutElement>();
        closeLayout.ignoreLayout = true;

        Image closeImage = closeObject.AddComponent<Image>();
        closeImage.color = UITheme.Surface;

        Button closeButton = closeObject.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        closeButton.onClick.AddListener(ClosePanel);

        TMP_Text closeText = MakeTMP(closeObject.transform, "X", 14);
        Stretch(closeText.gameObject);
        closeText.alignment = TextAlignmentOptions.Center;
        closeText.color = UITheme.Danger;
        closeText.fontStyle = FontStyles.Bold;
        UITheme.StyleButton(closeButton, UITheme.Surface, UITheme.Danger);
    }

    private void BuildHeaderRow(Transform parent)
    {
        GameObject hGO = UIRect("Header", parent);
        hGO.AddComponent<Image>().color = UITheme.Editor;
        LE(hGO, height: 24);

        HorizontalLayoutGroup hg = hGO.AddComponent<HorizontalLayoutGroup>();
        hg.padding = new RectOffset(10, 10, 3, 3);
        hg.spacing = UITheme.SpaceSm;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        Color hc = UITheme.TextSecondary;
        TMP_Text h1 = MakeTMP(hGO.transform, "SYSTEM", 10); LE(h1.gameObject, width: 100); h1.color = hc;
        TMP_Text h2 = MakeTMP(hGO.transform, "LV", 10); LE(h2.gameObject, width: 38); h2.color = hc; h2.alignment = TextAlignmentOptions.Center;
        TMP_Text h3 = MakeTMP(hGO.transform, "COST", 10); h3.color = hc;
        h3.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        TMP_Text h4 = MakeTMP(hGO.transform, "STATUS", 10); LE(h4.gameObject, width: 112); h4.color = hc; h4.alignment = TextAlignmentOptions.Center;
    }

    private void BuildRow(Transform parent, UnlockType type, string label)
    {
        GameObject rowGO = UIRect("Row_" + type, parent);
        rowGO.AddComponent<Image>().color = UITheme.Surface;
        LE(rowGO, height: 44);

        HorizontalLayoutGroup hg = rowGO.AddComponent<HorizontalLayoutGroup>();
        hg.padding = new RectOffset(10, 10, 5, 5);
        hg.spacing = UITheme.SpaceSm;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        // Name
        TMP_Text nameTxt = MakeTMP(rowGO.transform, label, 13);
        nameTxt.gameObject.name = "SystemName";
        nameTxt.color = UITheme.TextPrimary;
        LE(nameTxt.gameObject, width: 100);

        // Level
        TMP_Text lvlTxt = MakeTMP(rowGO.transform, "Lv0", 12);
        lvlTxt.gameObject.name = "Level";
        lvlTxt.color = UITheme.Success;
        lvlTxt.alignment = TextAlignmentOptions.Center;
        LE(lvlTxt.gameObject, width: 38);

        // Cost (flexible – chiếm phần còn lại)
        TMP_Text costTxt = MakeTMP(rowGO.transform, "...", 11);
        costTxt.gameObject.name = "Cost";
        costTxt.color = UITheme.TextSecondary;
        costTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        // Unlock button
        GameObject btnGO = UIRect("Btn", rowGO.transform);
        LE(btnGO, width: 112);

        Image btnImg = btnGO.AddComponent<Image>();
        Button btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = btnImg;

        TMP_Text btnTxt = MakeTMP(btnGO.transform, "UNLOCK", 10);
        btnTxt.gameObject.name = "ActionLabel";
        Stretch(btnTxt.gameObject);
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.color = UITheme.Canvas;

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
            buttonText = btnTxt,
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

    public bool AttachToggleToToolbar(RectTransform toolbar)
    {
        if (toolbar == null || _toggleButtonRoot == null) return false;
        if (_toggleButtonRoot.transform.parent == toolbar)
        {
            BuildSkillTreeGlyph(_toggleButtonRoot.transform);
            UITheme.StyleFlatButton(_toggleButtonRoot.GetComponent<Button>(),
                UITheme.CodeWindowControl, UITheme.CodeWindowTitle);
            return true;
        }

        _toggleButtonRoot.name = "ResearchTool";
        _toggleButtonRoot.transform.SetParent(toolbar, false);
        RectTransform rect = _toggleButtonRoot.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(GameUI.TopRightToolWidth, 34f);

        LayoutElement element = _toggleButtonRoot.GetComponent<LayoutElement>() ??
            _toggleButtonRoot.AddComponent<LayoutElement>();
        element.preferredWidth = GameUI.TopRightToolWidth;
        element.minWidth = GameUI.TopRightToolWidth;

        TMP_Text oldLabel = _toggleButtonRoot.GetComponentInChildren<TMP_Text>(true);
        if (oldLabel != null) oldLabel.gameObject.SetActive(false);
        BuildSkillTreeGlyph(_toggleButtonRoot.transform);

        Button button = _toggleButtonRoot.GetComponent<Button>();
        UITheme.StyleFlatButton(button, UITheme.CodeWindowControl, UITheme.CodeWindowTitle);
        _toggleButtonRoot.transform.SetAsLastSibling();
        return true;
    }

    private static void BuildSkillTreeGlyph(Transform parent)
    {
        Transform existing = parent.Find("SkillTreeGlyph");
        GameObject glyph = existing != null ? existing.gameObject : UIRect("SkillTreeGlyph", parent);
        Stretch(glyph);

        EnsureGlyphPart(glyph.transform, "Stem", new Vector2(0.5f, 0.52f),
            new Vector2(2f, 12f), UITheme.CodeWindowBorder);
        EnsureGlyphPart(glyph.transform, "Branch", new Vector2(0.5f, 0.38f),
            new Vector2(16f, 2f), UITheme.CodeWindowBorder);
        EnsureGlyphPart(glyph.transform, "TopNode", new Vector2(0.5f, 0.72f),
            new Vector2(6f, 6f), UITheme.CodeWindowTitle);
        EnsureGlyphPart(glyph.transform, "LeftNode", new Vector2(0.24f, 0.28f),
            new Vector2(6f, 6f), UITheme.CodeWindowTitle);
        EnsureGlyphPart(glyph.transform, "MiddleNode", new Vector2(0.5f, 0.28f),
            new Vector2(6f, 6f), UITheme.CodeWindowTitle);
        EnsureGlyphPart(glyph.transform, "RightNode", new Vector2(0.76f, 0.28f),
            new Vector2(6f, 6f), UITheme.CodeWindowTitle);
    }

    private static void EnsureGlyphPart(Transform parent, string name, Vector2 anchor,
        Vector2 size, Color color)
    {
        Transform existing = parent.Find(name);
        if (existing == null)
        {
            MakeGlyphPart(parent, name, anchor, size, color);
            return;
        }

        RectTransform rect = existing as RectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        Image image = existing.GetComponent<Image>();
        if (image != null) image.color = color;
    }

    private static void MakeGlyphPart(Transform parent, string name, Vector2 anchor, Vector2 size, Color color)
    {
        GameObject part = UIRect(name, parent);
        RectTransform rect = part.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        Image image = part.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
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
            bool atWorldCap = r.type == UnlockType.Expand && manager != null &&
                manager.GetWorldSize() >= manager.maxWorldSize;
            bool mazeLocked = r.type == UnlockType.Expand && manager != null &&
                manager.mazeManager != null && manager.mazeManager.IsActive;
            bool max = cost == null || atWorldCap;
            bool can = !max && !mazeLocked && inventory.HasEnough(cost);

            r.lvlText.text = max ? "MAX" : $"Lv {lv}";
            r.costText.text = max ? "—" : CostStr(cost);

            r.btn.interactable = can;

            bool required = IsRequiredForCurrentLesson(r.type);
            r.nameText.color = required
                ? UITheme.MysteryAmber
                : UITheme.TextPrimary;

            if (max)
            {
                r.buttonText.text = "MAXED";
                UITheme.StyleButton(r.btn, UITheme.Border, UITheme.TextSecondary);
            }
            else if (mazeLocked)
            {
                r.buttonText.text = "LOCKED: MAZE";
                UITheme.StyleButton(r.btn, UITheme.Surface, UITheme.MysteryAmber);
            }
            else if (can)
            {
                r.buttonText.text = "UNLOCK";
                UITheme.StyleButton(r.btn, UITheme.DroneCyan, UITheme.Canvas);
            }
            else
            {
                r.buttonText.text = "NEED " + MissingCostStr(cost);
                UITheme.StyleButton(r.btn, UITheme.Surface, UITheme.Danger);
            }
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

    private string MissingCostStr(List<ItemStack> costs)
    {
        if (costs == null || inventory == null) return "RESOURCES";
        foreach (ItemStack cost in costs)
        {
            float missing = Mathf.Max(0f, cost.amount - inventory.Get(cost.item));
            if (missing > 0f)
                return $"{Mathf.CeilToInt(missing)} {ShortItemName(cost.item)}";
        }
        return "RESOURCES";
    }

    private static string ShortItemName(ItemType item)
    {
        return item switch
        {
            ItemType.Fertilizer => "FERT",
            ItemType.WeirdSubstance => "WEIRD",
            ItemType.DroneCore => "CORE",
            _ => item.ToString().ToUpperInvariant()
        };
    }

    // ── UI factory ────────────────────────────────────────────────
    private static GameObject UIRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static Transform FindDeepChild(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == name) return child;
            Transform nested = FindDeepChild(child, name);
            if (nested != null) return nested;
        }
        return null;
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
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        UITypeStyle style = size >= 14 ? UITypeStyle.Heading : size <= 10 ? UITypeStyle.Caption : UITypeStyle.Body;
        UITheme.Apply(tmp, style);
        tmp.fontSize = size;
        return tmp;
    }

    private static void LE(GameObject go, float width = -1, float height = -1)
    {
        LayoutElement le = go.AddComponent<LayoutElement>();
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
    }
}

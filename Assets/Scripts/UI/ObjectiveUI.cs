// ═══════════════════════════════════════════════════════════════
// ObjectiveUI.cs  –  Hiện objective panel + Level Complete overlay
// Tự tạo UI bằng code, không cần prefab
// ═══════════════════════════════════════════════════════════════
// SETUP:
//   1. Tạo Empty GameObject "ObjectiveUI" trong Canvas
//   2. Add Component → ObjectiveUI
//   3. Inspector: gán levelManager
// ═══════════════════════════════════════════════════════════════
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DefaultExecutionOrder(200)]
public class ObjectiveUI : MonoBehaviour
{
    [Header("References")]
    public LevelManager levelManager;

    // ── Runtime ───────────────────────────────────────────────────
    [Header("Authored Objective UI (editable in Hierarchy)")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _subtitleText;
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private TMP_Text _conceptTag;
    [SerializeField] private TMP_Text _lessonHintText;
    [SerializeField] private RectTransform _objectiveContent;
    [SerializeField] private CollapsiblePanelToggle _panelToggle;

    // 1 dòng objective trong panel: dữ liệu objective + các Text/Image
    // hiển thị nó. Dùng class thường thay vì tuple để dễ đọc từng field.
    private class ObjectiveRow
    {
        public Objective obj;
        public TMP_Text desc;
        public TMP_Text prog;
        public Image bar;

        public ObjectiveRow(Objective obj, TMP_Text desc, TMP_Text prog, Image bar)
        {
            this.obj = obj;
            this.desc = desc;
            this.prog = prog;
            this.bar = bar;
        }
    }
    private readonly List<ObjectiveRow> _rows = new List<ObjectiveRow>();

    [SerializeField] private GameObject _completeOverlay;
    [SerializeField] private TMP_Text _completeTitle;
    [SerializeField] private TMP_Text _completeMsg;
    [SerializeField] private GameObject _recoveredLogPanel;
    [SerializeField] private TMP_Text _recoveredLogText;

    [SerializeField] private GameObject _timeUpOverlay;
    [SerializeField] private TMP_Text _timeUpMsg;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // TỰ BẢO VỆ: nếu quên gán Level Manager (ví dụ: ObjectiveUI bị copy sót
        // lại vào scene không có LevelManager như Tutorial), tự tắt hẳn GameObject
        // này. Tránh render panel rỗng với text mặc định ("SEQUENCE"/"Level") đè
        // lên UI khác, và tránh raycastTarget của panel chặn nhầm click.
        if (levelManager == null)
        {
            Debug.LogWarning("[ObjectiveUI] Không có Level Manager được gán -> tự tắt. " +
                "Nếu scene này không cần objective tracking (vd: Tutorial), hãy xóa " +
                "hẳn GameObject ObjectiveUI khỏi Hierarchy.");
            gameObject.SetActive(false);
            return;
        }

        // Full-canvas overlay
        RectTransform rt = gameObject.GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        BuildObjectivePanel();
        // Wire the always-visible tab before optional overlays. LevelManager
        // initializes at order 100; this controller runs at 200 so its rows
        // are populated from the actual selected level before first display.
        SetupObjectiveToggle();
        BuildCompleteOverlay();
        BuildTimeUpOverlay();

        WireOverlayButtons();

        levelManager.OnObjectiveUpdated += OnObjUpdated;
        levelManager.OnLevelComplete += OnLevelComplete;
        levelManager.OnTimeUp += OnTimeUp;
        levelManager.OnTimerUpdated += OnTimerUpdated;
        InitFromLevel(levelManager.CurrentLevel);
    }

    [ContextMenu("Authoring/Build Objective UI Hierarchy")]
    public void BuildAuthoredHierarchy()
    {
        if (Application.isPlaying || levelManager == null) return;
        RectTransform rt = gameObject.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
        BuildObjectivePanel();
        BuildCompleteOverlay();
        BuildTimeUpOverlay();
        SetupObjectiveToggle();
        WireOverlayButtons();
    }

    private void SetupObjectiveToggle()
    {
        if (_panelToggle == null)
        {
            Transform existing = transform.Find("ToggleTab_OBJECTIVES");
            if (existing != null)
            {
                _panelToggle = existing.GetComponent<CollapsiblePanelToggle>() ??
                    existing.gameObject.AddComponent<CollapsiblePanelToggle>();
            }
        }

        if (_panelToggle == null)
        {
            _panelToggle = CollapsibleUI.CreateToggleTab(
                transform, _panel, "OBJECTIVES",
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-10, 10), new Vector2(140, 32),
                UITheme.Surface, false).GetComponent<CollapsiblePanelToggle>();
        }

        Button button = _panelToggle.GetComponent<Button>();
        TMP_Text label = _panelToggle.GetComponentInChildren<TMP_Text>(true);
        _panelToggle.Configure(_panel, label, "OBJECTIVES", expanded =>
        {
            if (expanded)
                UnityEngine.Object.FindAnyObjectByType<ResearchUI>()?.ClosePanel();
        });
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(_panelToggle.Toggle);
            UITheme.StyleButton(button, UITheme.Surface, UITheme.TextPrimary);
        }
        _panelToggle.SetExpanded(false);
    }

    private void WireOverlayButtons()
    {
        Transform completeRow = _completeOverlay != null
            ? _completeOverlay.transform.Find("Card/BtnRow")
            : null;
        if (completeRow != null)
        {
            Button[] buttons = completeRow.GetComponentsInChildren<Button>(true);
            if (buttons.Length > 0)
            {
                buttons[0].onClick.RemoveAllListeners();
                buttons[0].onClick.AddListener(() => levelManager?.RestartLevel());
            }
            if (buttons.Length > 1)
            {
                buttons[1].onClick.RemoveAllListeners();
                buttons[1].onClick.AddListener(() => levelManager?.GoToNextLevel());
            }
            if (buttons.Length > 2)
            {
                buttons[2].onClick.RemoveAllListeners();
                buttons[2].onClick.AddListener(() => levelManager?.GoToLevelSelect());
            }
        }

        Transform timeUpRow = _timeUpOverlay != null
            ? _timeUpOverlay.transform.Find("Card/BtnRow")
            : null;
        if (timeUpRow != null)
        {
            Button[] buttons = timeUpRow.GetComponentsInChildren<Button>(true);
            if (buttons.Length > 0)
            {
                buttons[0].onClick.RemoveAllListeners();
                buttons[0].onClick.AddListener(() => levelManager?.RestartLevel());
            }
            if (buttons.Length > 1)
            {
                buttons[1].onClick.RemoveAllListeners();
                buttons[1].onClick.AddListener(() => levelManager?.GoToLevelSelect());
            }
        }
    }

    private void OnDestroy()
    {
        if (levelManager != null)
        {
            levelManager.OnObjectiveUpdated -= OnObjUpdated;
            levelManager.OnLevelComplete -= OnLevelComplete;
            levelManager.OnTimeUp -= OnTimeUp;
            levelManager.OnTimerUpdated -= OnTimerUpdated;
        }
    }

    /// <summary>Closes the lesson panel while keeping its tab state accurate.</summary>
    public void ClosePanel() => _panelToggle?.SetExpanded(false);

    // ─────────────────────────────────────────────────────────────
    #region Build UI

    private void BuildObjectivePanel()
    {
        if (_panel == null)
        {
            Transform existing = transform.Find("ObjPanel");
            if (existing != null) _panel = existing.gameObject;
        }
        if (_panel != null)
        {
            if (_objectiveContent == null)
                _objectiveContent = FindDeepChild(_panel.transform, "ObjectiveContent") as RectTransform;
            _conceptTag ??= FindDeepChild(_panel.transform, "ConceptTag")?.GetComponent<TMP_Text>();
            _titleText ??= FindDeepChild(_panel.transform, "LevelTitle")?.GetComponent<TMP_Text>();
            _subtitleText ??= FindDeepChild(_panel.transform, "LevelSubtitle")?.GetComponent<TMP_Text>();
            _lessonHintText ??= FindDeepChild(_panel.transform, "HintText")?.GetComponent<TMP_Text>();
            _timerText ??= FindDeepChild(_panel.transform, "Timer")?.GetComponent<TMP_Text>();
            return;
        }

        // Bottom-right mission card: preserve the scene composition chosen by the user.
        _panel = UIRect("ObjPanel", transform);
        SetRT(_panel, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0),
              new Vector2(-10, 50), new Vector2(290, 278));

        Image panelImage = _panel.AddComponent<Image>();
        panelImage.color = UITheme.Panel;

        GameObject accent = UIRect("MissionAccent", _panel.transform);
        RectTransform accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(3f, 0f);
        Image accentImage = accent.AddComponent<Image>();
        accentImage.color = UITheme.DroneCyan;
        accentImage.raycastTarget = false;

        GameObject header = UIRect("LessonHeader", _panel.transform);
        SetRT(header, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
              Vector2.zero, new Vector2(0, 150));
        VerticalLayoutGroup vg = header.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(14, 12, 10, 8);
        vg.spacing = UITheme.SpaceXs;
        vg.childControlHeight = true;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        GameObject viewport = UIRect("ObjectiveViewport", _panel.transform);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(14, 10);
        viewportRect.offsetMax = new Vector2(-12, -158);
        Image viewportImage = viewport.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        Mask viewportMask = viewport.AddComponent<Mask>();
        viewportMask.showMaskGraphic = false;

        GameObject content = UIRect("ObjectiveContent", viewport.transform);
        _objectiveContent = content.GetComponent<RectTransform>();
        _objectiveContent.anchorMin = new Vector2(0, 1);
        _objectiveContent.anchorMax = new Vector2(1, 1);
        _objectiveContent.pivot = new Vector2(0.5f, 1);
        _objectiveContent.anchoredPosition = Vector2.zero;
        _objectiveContent.sizeDelta = Vector2.zero;
        VerticalLayoutGroup contentLayout = content.AddComponent<VerticalLayoutGroup>();
        contentLayout.spacing = UITheme.SpaceSm;
        contentLayout.childControlHeight = true;
        contentLayout.childControlWidth = true;
        contentLayout.childForceExpandHeight = false;
        contentLayout.childForceExpandWidth = true;
        ContentSizeFitter contentFitter = content.AddComponent<ContentSizeFitter>();
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = _panel.AddComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = _objectiveContent;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        // Concept tag badge
        _conceptTag = MakeTMP(header.transform, "SEQUENCE", 10);
        _conceptTag.gameObject.name = "ConceptTag";
        _conceptTag.color = UITheme.DroneCyan;
        _conceptTag.alignment = TextAlignmentOptions.MidlineLeft;
        _conceptTag.fontStyle = FontStyles.Bold;
        LE(_conceptTag.gameObject, height: 15);

        // Level title
        _titleText = MakeTMP(header.transform, "Level", 14);
        _titleText.gameObject.name = "LevelTitle";
        _titleText.color = UITheme.TextPrimary;
        _titleText.alignment = TextAlignmentOptions.MidlineLeft;
        LE(_titleText.gameObject, height: 20);

        _subtitleText = MakeTMP(header.transform, "", 11);
        _subtitleText.gameObject.name = "LevelSubtitle";
        _subtitleText.color = UITheme.TextSecondary;
        _subtitleText.alignment = TextAlignmentOptions.MidlineLeft;
        _subtitleText.textWrappingMode = TextWrappingModes.Normal;
        LE(_subtitleText.gameObject, height: 20);

        GameObject hintBox = UIRect("LessonHint", header.transform);
        hintBox.AddComponent<Image>().color = UITheme.Surface;
        LE(hintBox, height: 42);

        _lessonHintText = MakeTMP(hintBox.transform, "", 10);
        _lessonHintText.gameObject.name = "HintText";
        _lessonHintText.color = UITheme.MysteryAmber;
        _lessonHintText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform hintTextRT = _lessonHintText.rectTransform;
        hintTextRT.anchorMin = Vector2.zero;
        hintTextRT.anchorMax = Vector2.one;
        hintTextRT.offsetMin = new Vector2(7, 5);
        hintTextRT.offsetMax = new Vector2(-7, -5);

        // Timer (ẩn nếu không có time limit)
        _timerText = MakeTMP(header.transform, "", 12);
        _timerText.gameObject.name = "Timer";
        _timerText.color = UITheme.MysteryAmber;
        _timerText.alignment = TextAlignmentOptions.MidlineLeft;
        LE(_timerText.gameObject, height: 14);

        // Divider
        GameObject div = UIRect("Divider", header.transform);
        div.AddComponent<Image>().color = UITheme.Border;
        LE(div, height: 1);

        // Objectives label
        TMP_Text objLabel = MakeTMP(header.transform, "MISSION CHECKLIST", 10);
        objLabel.color = UITheme.TextSecondary;
        objLabel.fontStyle = FontStyles.Bold;
        LE(objLabel.gameObject, height: 14);
    }

    private void AddObjectiveRow(Objective obj)
    {
        GameObject row = UIRect("Obj_" + obj.type, _objectiveContent);
        row.AddComponent<Image>().color = UITheme.Surface;

        // FIX: bỏ height cố định 44 -> dùng ContentSizeFitter để row TỰ CO
        // GIÃN theo nội dung thật. Trước đây nếu description dài (VD: "Viết
        // script dùng ít nhất 1 hàm def") bị TMP tự xuống 2 dòng, dòng 2 sẽ
        // tràn ra ngoài khung 44px cố định, đè lên progress bar bên dưới.
        ContentSizeFitter rowCsf = row.AddComponent<ContentSizeFitter>();
        rowCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        VerticalLayoutGroup vg2 = row.AddComponent<VerticalLayoutGroup>();
        vg2.padding = new RectOffset(10, 10, 7, 7);
        vg2.spacing = UITheme.SpaceXs;
        // FIX: bật childControlHeight để layout hỏi TMP "cần cao bao nhiêu"
        // (TMP tự báo đúng theo số dòng thực tế), thay vì ép cứng 1 dòng.
        vg2.childControlHeight = true;
        vg2.childControlWidth = true;
        vg2.childForceExpandHeight = false;
        vg2.childForceExpandWidth = true;

        // Description text - KHÔNG set height cố định nữa, để TMP tự tính
        // theo nội dung thực tế (1 dòng hay 2 dòng đều hiển thị đủ, không che)
        TMP_Text desc = MakeTMP(row.transform, obj.description, 11);
        desc.color = UITheme.TextPrimary;
        desc.textWrappingMode = TextWrappingModes.Normal;   // đảm bảo xuống dòng thay vì tràn ngang

        // Progress row (bar + text) - vẫn giữ height cố định 16, không đổi
        GameObject progRow = UIRect("ProgRow", row.transform);
        LE(progRow, height: 18);

        HorizontalLayoutGroup hg = progRow.AddComponent<HorizontalLayoutGroup>();
        hg.padding = new RectOffset(0, 0, 0, 0);
        hg.spacing = UITheme.SpaceSm;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        // Bar background
        GameObject barBG = UIRect("BarBG", progRow.transform);
        barBG.AddComponent<Image>().color = UITheme.Border;
        LE(barBG, width: 175);

        // Bar fill – dùng Image.fillAmount thay vì sizeDelta
        // → không cần biết parent rect.width (tránh bug width=0 ở frame đầu)
        GameObject barFill = UIRect("BarFill", barBG.transform);
        Image barFillImg = barFill.AddComponent<Image>();
        // QUAN TRỌNG: Image.Type.Filled cần có sprite, nếu không Unity
        // sẽ BỎ QUA fillAmount và luôn vẽ hình vuông đầy (đây là bug
        // khiến progress bar trông như lúc nào cũng đầy dù số liệu đúng)
        barFillImg.sprite = GetWhiteSprite();
        barFillImg.color = UITheme.DroneCyan;
        barFillImg.type = Image.Type.Filled;
        barFillImg.fillMethod = Image.FillMethod.Horizontal;
        barFillImg.fillOrigin = 0;   // điền từ trái sang phải
        barFillImg.fillAmount = 0f;

        RectTransform barRT = barFill.GetComponent<RectTransform>();
        barRT.anchorMin = Vector2.zero;
        barRT.anchorMax = Vector2.one;
        barRT.sizeDelta = Vector2.zero;
        barRT.anchoredPosition = Vector2.zero;

        // Progress text
        TMP_Text prog = MakeTMP(progRow.transform, "0/0", 11);
        prog.color = UITheme.TextSecondary;
        prog.alignment = TextAlignmentOptions.MidlineRight;
        LE(prog.gameObject, width: 76);

        _rows.Add(new ObjectiveRow(obj, desc, prog, barFillImg));
    }

    private void BuildCompleteOverlay()
    {
        if (_completeOverlay == null)
        {
            Transform existing = transform.Find("CompleteOverlay");
            if (existing != null) _completeOverlay = existing.gameObject;
        }
        if (_completeOverlay != null)
        {
            _completeTitle ??= FindDeepChild(_completeOverlay.transform, "CompleteTitle")?.GetComponent<TMP_Text>();
            _completeMsg ??= FindDeepChild(_completeOverlay.transform, "CompleteMessage")?.GetComponent<TMP_Text>();
            Transform recovered = FindDeepChild(_completeOverlay.transform, "RecoveredLog");
            if (_recoveredLogPanel == null && recovered != null) _recoveredLogPanel = recovered.gameObject;
            _recoveredLogText ??= FindDeepChild(_completeOverlay.transform, "RecoveredLogText")?.GetComponent<TMP_Text>();
            Transform existingCard = _completeOverlay.transform.Find("Card");
            if (existingCard != null)
            {
                (existingCard as RectTransform).sizeDelta = new Vector2(420f, 322f);
                EnsureCompletionSuccessBlock(existingCard);
                if (_recoveredLogPanel != null) LE(_recoveredLogPanel, height: 96f);
                UIThemeMotion motion = _completeOverlay.GetComponent<UIThemeMotion>() ??
                    _completeOverlay.AddComponent<UIThemeMotion>();
                motion.Prepare(existingCard as RectTransform);
            }
            _completeOverlay.SetActive(false);
            return;
        }

        _completeOverlay = UIRect("CompleteOverlay", transform);
        SetRT(_completeOverlay, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
              Vector2.zero, Vector2.zero);

        // Semi-transparent bg
        Image bg = _completeOverlay.AddComponent<Image>();
        bg.color = UITheme.WithAlpha(UITheme.Canvas, 0.86f);

        // Card
        GameObject card = UIRect("Card", _completeOverlay.transform);
        SetRT(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
              new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 322));
        card.AddComponent<Image>().color = UITheme.Panel;

        VerticalLayoutGroup vg = card.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(UITheme.SpaceLg, UITheme.SpaceLg, UITheme.SpaceLg, UITheme.SpaceLg);
        vg.spacing = UITheme.SpaceMd;
        vg.childControlHeight = true;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        // Mission success is one explicit green block; narrative stays in the
        // separate amber Recovered Log section below it.
        EnsureCompletionSuccessBlock(card.transform);

        // Narrative reward is intentionally separate from mission success.
        _recoveredLogPanel = UIRect("RecoveredLog", card.transform);
        Image logBackground = _recoveredLogPanel.AddComponent<Image>();
        logBackground.color = UITheme.WithAlpha(UITheme.MysteryAmber, 0.08f);
        Outline logBorder = _recoveredLogPanel.AddComponent<Outline>();
        logBorder.effectColor = UITheme.WithAlpha(UITheme.MysteryAmber, 0.72f);
        logBorder.effectDistance = new Vector2(1f, -1f);
        LE(_recoveredLogPanel, height: 96);

        TMP_Text logLabel = MakeTMP(_recoveredLogPanel.transform, "RECOVERED LOG", 10);
        logLabel.color = UITheme.MysteryAmber;
        logLabel.fontStyle = FontStyles.Bold;
        RectTransform logLabelRect = logLabel.rectTransform;
        logLabelRect.anchorMin = new Vector2(0f, 1f);
        logLabelRect.anchorMax = new Vector2(1f, 1f);
        logLabelRect.pivot = new Vector2(0.5f, 1f);
        logLabelRect.anchoredPosition = new Vector2(0f, -10f);
        logLabelRect.sizeDelta = new Vector2(-24f, 18f);

        _recoveredLogText = MakeTMP(_recoveredLogPanel.transform, "", 11);
        _recoveredLogText.gameObject.name = "RecoveredLogText";
        _recoveredLogText.color = UITheme.TextPrimary;
        _recoveredLogText.alignment = TextAlignmentOptions.TopLeft;
        _recoveredLogText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform recoveredTextRect = _recoveredLogText.rectTransform;
        recoveredTextRect.anchorMin = Vector2.zero;
        recoveredTextRect.anchorMax = Vector2.one;
        recoveredTextRect.offsetMin = new Vector2(12f, 10f);
        recoveredTextRect.offsetMax = new Vector2(-12f, -34f);

        // Buttons
        GameObject btnRow = UIRect("BtnRow", card.transform);
        LE(btnRow, height: 44);

        HorizontalLayoutGroup hg = btnRow.AddComponent<HorizontalLayoutGroup>();
        hg.spacing = UITheme.SpaceSm;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        MakeButton(btnRow.transform, "CHƠI LẠI", UITheme.Surface, () => levelManager?.RestartLevel(), width: 100);
        MakeButton(btnRow.transform, "TIẾP TỤC", UITheme.DroneCyan, () => levelManager?.GoToNextLevel(), width: 130);
        MakeButton(btnRow.transform, "LỘ TRÌNH", UITheme.Surface, () => levelManager?.GoToLevelSelect(), width: 100);

        _completeOverlay.AddComponent<UIThemeMotion>().Prepare(card.GetComponent<RectTransform>());
        _completeOverlay.SetActive(false);
    }

    private void EnsureCompletionSuccessBlock(Transform card)
    {
        Transform success = card.Find("SuccessBlock");
        if (success == null)
        {
            GameObject successObject = UIRect("SuccessBlock", card);
            success = successObject.transform;
            success.SetAsFirstSibling();
            Image successBackground = successObject.AddComponent<Image>();
            successBackground.color = UITheme.WithAlpha(UITheme.Success, 0.08f);
            Outline successBorder = successObject.AddComponent<Outline>();
            successBorder.effectColor = UITheme.WithAlpha(UITheme.Success, 0.72f);
            successBorder.effectDistance = new Vector2(1f, -1f);
        }
        LE(success.gameObject, height: 98f);

        _completeTitle ??= FindDeepChild(card, "CompleteTitle")?.GetComponent<TMP_Text>();
        _completeMsg ??= FindDeepChild(card, "CompleteMessage")?.GetComponent<TMP_Text>();
        if (_completeTitle == null)
        {
            _completeTitle = MakeTMP(success, "SUCCESS  /  LESSON COMPLETE", 18);
            _completeTitle.gameObject.name = "CompleteTitle";
        }
        if (_completeMsg == null)
        {
            _completeMsg = MakeTMP(success, "", 13);
            _completeMsg.gameObject.name = "CompleteMessage";
        }

        _completeTitle.transform.SetParent(success, false);
        _completeTitle.fontSize = 18f;
        _completeTitle.color = UITheme.Success;
        _completeTitle.alignment = TextAlignmentOptions.Center;
        RectTransform titleRect = _completeTitle.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -10f);
        titleRect.sizeDelta = new Vector2(-24f, 34f);

        _completeMsg.transform.SetParent(success, false);
        _completeMsg.color = UITheme.TextPrimary;
        _completeMsg.alignment = TextAlignmentOptions.Center;
        _completeMsg.textWrappingMode = TextWrappingModes.Normal;
        RectTransform messageRect = _completeMsg.rectTransform;
        messageRect.anchorMin = Vector2.zero;
        messageRect.anchorMax = Vector2.one;
        messageRect.offsetMin = new Vector2(12f, 8f);
        messageRect.offsetMax = new Vector2(-12f, -46f);
    }

    // Overlay khi hết giờ - tông khích lệ, KHÔNG phạt nặng (game giáo dục,
    // học sinh cần cảm thấy an toàn khi thử lại chứ không phải "thua cuộc").
    // Tài nguyên/unlock đã tích lũy KHÔNG bị mất - chỉ objective của level
    // hiện tại reset khi bấm Thử lại (qua RestartLevel() có sẵn).
    private void BuildTimeUpOverlay()
    {
        if (_timeUpOverlay == null)
        {
            Transform existing = transform.Find("TimeUpOverlay");
            if (existing != null) _timeUpOverlay = existing.gameObject;
        }
        if (_timeUpOverlay != null)
        {
            _timeUpMsg ??= FindDeepChild(_timeUpOverlay.transform, "TimeUpMessage")?.GetComponent<TMP_Text>();
            _timeUpOverlay.SetActive(false);
            return;
        }

        _timeUpOverlay = UIRect("TimeUpOverlay", transform);
        SetRT(_timeUpOverlay, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
              Vector2.zero, Vector2.zero);

        Image bg = _timeUpOverlay.AddComponent<Image>();
        bg.color = UITheme.WithAlpha(UITheme.Canvas, 0.86f);

        GameObject card = UIRect("Card", _timeUpOverlay.transform);
        SetRT(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
              new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 230));
        // Nền ngả cam/nâu nhẹ - khác complete (xanh) nhưng không phải đỏ báo động
        card.AddComponent<Image>().color = UITheme.Panel;

        VerticalLayoutGroup vg = card.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(UITheme.SpaceLg, UITheme.SpaceLg, UITheme.SpaceLg, UITheme.SpaceLg);
        vg.spacing = UITheme.SpaceMd;
        vg.childControlHeight = true;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        TMP_Text title = MakeTMP(card.transform, "TIME LIMIT REACHED", 22);
        title.gameObject.name = "TimeUpTitle";
        title.color = UITheme.MysteryAmber;
        title.alignment = TextAlignmentOptions.Center;
        LE(title.gameObject, height: 36);

        _timeUpMsg = MakeTMP(card.transform, "", 13);
        _timeUpMsg.gameObject.name = "TimeUpMessage";
        _timeUpMsg.color = UITheme.TextPrimary;
        _timeUpMsg.alignment = TextAlignmentOptions.Center;
        LE(_timeUpMsg.gameObject, height: 55);

        GameObject btnRow = UIRect("BtnRow", card.transform);
        LE(btnRow, height: 44);

        HorizontalLayoutGroup hg = btnRow.AddComponent<HorizontalLayoutGroup>();
        hg.spacing = UITheme.SpaceSm;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        // Không có nút "Level tiếp" - chưa hoàn thành thì không cho qua level mới
        MakeButton(btnRow.transform, "THỬ LẠI", UITheme.DroneCyan, () => levelManager?.RestartLevel(), width: 150);
        MakeButton(btnRow.transform, "CHỌN LEVEL", UITheme.Surface, () => levelManager?.GoToLevelSelect(), width: 170);

        _timeUpOverlay.SetActive(false);
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Init & Refresh

    private void InitFromLevel(LevelDef def)
    {
        if (def == null) return;

        _titleText.text = $"{def.title}";
        _conceptTag.text = def.conceptTag;
        _subtitleText.text = def.subtitle;
        _lessonHintText.text = string.IsNullOrEmpty(def.hint)
            ? "MỞ CODE VÀ CHẠY SCRIPT MẪU"
            : "BƯỚC TIẾP THEO\n" + def.hint;
        _timerText.text = def.timeLimit > 0 ? FormatTime(def.timeLimit) : "";
        _timerText.gameObject.SetActive(def.timeLimit > 0);

        _rows.Clear();
        foreach (Objective obj in def.objectives)
            AddObjectiveRow(obj);

        // QUAN TRỌNG: Unity không tự tính lại layout ngay khi build nhiều
        // LayoutGroup lồng nhau (panel > row > progRow > bar) bằng code
        // trong cùng 1 frame. Nếu không ép rebuild, frame đầu tiên sẽ hiện
        // kích thước SAI (ô méo, số liệu trôi lung tung) cho tới khi có
        // trigger nào khác vô tình làm Unity tính lại (resize cửa sổ, v.v.)
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_objectiveContent);

        RefreshAll();
    }

    private void RefreshAll()
    {
        foreach (ObjectiveRow row in _rows)
            RefreshRow(row.obj, row.desc, row.prog, row.bar);
    }

    private void RefreshRow(Objective obj, TMP_Text desc, TMP_Text prog, Image bar)
    {
        float pct = obj.targetAmount > 0 ? obj.current / obj.targetAmount : 0f;
        pct = Mathf.Clamp01(pct);

        prog.text = obj.completed
            ? "DONE  ✓"
            : obj.type == ObjectiveType.RunScript
                ? "PENDING"
                : $"{(int)obj.current}/{(int)obj.targetAmount}";

        // fillAmount: 0.0 → 1.0, không phụ thuộc vào rect.width
        bar.fillAmount = pct;

        bar.color = obj.completed ? UITheme.Success : UITheme.DroneCyan;

        desc.color = obj.completed ? UITheme.Success : UITheme.TextPrimary;
        prog.color = obj.completed ? UITheme.Success : UITheme.TextSecondary;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Event Callbacks

    private void OnObjUpdated(Objective obj)
    {
        foreach (ObjectiveRow row in _rows)
        {
            if (row.obj == obj)
            {
                RefreshRow(row.obj, row.desc, row.prog, row.bar);
                break;
            }
        }
    }

    private void OnTimerUpdated(float secondsLeft)
    {
        if (_timerText == null) return;
        _timerText.text = FormatTime(secondsLeft);

        // Cảnh báo sớm: đổi màu đỏ khi còn dưới 10s, để người chơi biết
        // trước mà chuẩn bị thay vì bị bất ngờ khi hết giờ.
        _timerText.color = secondsLeft <= 10f ? UITheme.Danger : UITheme.MysteryAmber;
    }

    private void OnLevelComplete(LevelDef def)
    {
        if (_completeOverlay == null) return;
        LevelDef next = LevelData.Get(def.id + 1);
        _completeMsg.text = $"ĐÃ HỌC: {def.conceptTag}\n{def.subtitle}";
        _completeMsg.text += next != null
            ? $"\nTIẾP THEO: Bài {next.id + 1} — {next.title}"
            : "\nBẠN ĐÃ HOÀN THÀNH TOÀN BỘ LỘ TRÌNH!";

        bool hasRecoveredLog = !string.IsNullOrEmpty(def.storyLog);
        _recoveredLogPanel.SetActive(hasRecoveredLog);
        if (hasRecoveredLog) _recoveredLogText.text = def.storyLog;
        _completeOverlay.SetActive(true);
    }

    // FIX: trước đây hết giờ chỉ dừng đếm ngược, không có hệ quả gì -
    // học sinh không nhận ra gì đã xảy ra. Giờ: dừng script (đã xử lý ở
    // LevelManager), hiện overlay rõ ràng, cho lựa chọn Thử lại hoặc
    // Chọn Level khác. Tài nguyên/unlock đã tích lũy KHÔNG bị mất.
    private void OnTimeUp(LevelDef def)
    {
        if (_timeUpOverlay == null) return;
        _timeUpMsg.text =
            $"Bạn chưa hoàn thành kịp mục tiêu trong {def.timeLimit:0}s.\n" +
            "Không sao, thử lại lần nữa nhé!";
        _timeUpOverlay.SetActive(true);
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region UI Helpers

    private static string FormatTime(float s)
    {
        int m = (int)s / 60, sec = (int)s % 60;
        return m > 0 ? $"TIME  {m}:{sec:D2}" : $"TIME  {sec}s";
    }

    // Sprite trắng 1x1 dùng chung cho mọi Image.Type.Filled (progress bar).
    // Texture2D.whiteTexture là texture built-in của Unity, luôn có sẵn.
    private static Sprite _whiteSprite;
    private static Sprite GetWhiteSprite()
    {
        if (_whiteSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }
        return _whiteSprite;
    }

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
        rt.anchorMin = ancMin; rt.anchorMax = ancMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static TMP_Text MakeTMP(Transform parent, string text, int size)
    {
        GameObject go = new GameObject("Txt", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        UITypeStyle style = size >= 14 ? UITypeStyle.Heading : size <= 10 ? UITypeStyle.Caption : UITypeStyle.Body;
        UITheme.Apply(t, style);
        t.fontSize = size;
        return t;
    }

    private static void LE(GameObject go, float width = -1, float height = -1)
    {
        if (go == null) return;
        LayoutElement[] elements = go.GetComponents<LayoutElement>();
        LayoutElement le = elements.Length > 0 ? elements[0] : go.AddComponent<LayoutElement>();
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }

        // Repeated authoring passes must be idempotent. Older passes could add
        // another LayoutElement whose larger value overruled the refreshed one.
        for (int i = 1; i < elements.Length; i++)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(elements[i]);
            else UnityEngine.Object.DestroyImmediate(elements[i]);
        }
    }

    private static void MakeButton(Transform parent, string label, Color color,
                                   UnityEngine.Events.UnityAction onClick, float width = 100)
    {
        GameObject go = UIRect("Btn_" + label, parent);
        LE(go, width: width);
        Image img = go.AddComponent<Image>();
        img.color = color;
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        TMP_Text txt = MakeTMP(go.transform, label, 13);
        RectTransform rt = txt.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = rt.anchoredPosition = Vector2.zero;
        txt.alignment = TextAlignmentOptions.Center;
        UITheme.StyleButton(btn, color, color == UITheme.DroneCyan ? UITheme.Canvas : UITheme.TextPrimary);
    }

    #endregion
}

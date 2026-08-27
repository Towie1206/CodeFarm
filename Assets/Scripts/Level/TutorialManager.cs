// ═══════════════════════════════════════════════════════════════
// TutorialManager.cs  –  Hướng dẫn từng bước với UI scene-authored
// v2 – Rewrite hoàn toàn, fix bug step.type không tồn tại
// ═══════════════════════════════════════════════════════════════
// SETUP trong Tutorial scene:
//   1. Canvas → Create Empty → "TutorialManager"
//   2. Add Component → TutorialManager
//   3. Inspector: gán scriptingEngine + inventory
//   LƯU Ý: Tutorial scene KHÔNG dùng LevelManager / ObjectiveUI
//           TutorialManager tự quản lý toàn bộ
// ═══════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    // ── References ────────────────────────────────────────────────
    [Header("Assign in Inspector")]
    public ScriptingEngine scriptingEngine;
    public InventorySystem inventory;

    // ── Step data class (private, không phải MonoBehaviour) ──────
    private class Step
    {
        public string title;
        public string message;      // nội dung hiển thị trong bubble
        public string code;         // null = không thay code editor
        public Func<bool> condition;    // null = Next button luôn active
        public string hint;         // text hiện khi chờ condition
        public TutorialFocus focus;
        //   dùng {hay} trong hint → được thay bằng số Hay hiện tại
        public bool autoAdvance = false;  // true = tự qua sau delay (không cần bấm)
        public float autoDelay = 3f;
    }

    private enum TutorialFocus
    {
        None,
        Workspace,
        RunButton,
        CodeInput,
        Resources,
        Output
    }

    // ── Runtime state ─────────────────────────────────────────────
    private List<Step> _steps;
    private int _stepIdx = 0;
    private bool _scriptRan = false;
    private float _hayAmount = 0f;

    // Lưu delegate để unsubscribe đúng
    private Action _onFinishedDelegate;
    private Action<ItemType, float> _onItemChangedDelegate;

    // ── UI refs ───────────────────────────────────────────────────
    [Header("Authored Tutorial UI (editable in Hierarchy)")]
    [SerializeField] private GameObject _presentation;
    [SerializeField] private GameObject _bubble;
    [SerializeField] private TMP_Text _counterText;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _msgText;
    [SerializeField] private GameObject _hintPanel;
    [SerializeField] private TMP_Text _hintText;
    [SerializeField] private Button _nextBtn;
    [SerializeField] private TMP_Text _nextBtnLabel;
    [SerializeField] private Button _skipBtn;
    [SerializeField] private CollapsiblePanelToggle _panelToggle;
    [SerializeField] private RectTransform _focusFrame;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        PrepareRoot();
        EnsureAuthoredHierarchy();
        BindAuthoredHierarchy();
        WireControls();
        SetupTutorialToggle(startExpanded: true);
        transform.SetAsLastSibling();

        DefineSteps();
        ShowStep(0);

        // Ép Unity tính lại layout ngay - tránh bug hiện sai kích thước ở
        // frame đầu khi build nhiều LayoutGroup lồng nhau bằng code (giống
        // bug đã gặp ở ObjectiveUI).
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble.GetComponent<RectTransform>());

        // Subscribe events – lưu delegate vào field để unsubscribe được đúng
        _onFinishedDelegate = () => _scriptRan = true;
        if (scriptingEngine != null)
            scriptingEngine.OnFinished += _onFinishedDelegate;

        _onItemChangedDelegate = (item, val) =>
        {
            if (item == ItemType.Hay) _hayAmount = val;
        };
        if (inventory != null)
            inventory.OnItemChanged += _onItemChangedDelegate;

        StartCoroutine(ConditionLoop());
    }

    [ContextMenu("Authoring/Build Tutorial UI Hierarchy")]
    public void BuildAuthoredHierarchy()
    {
        if (Application.isPlaying) return;
        PrepareRoot();
        if (_presentation == null)
        {
            Transform existing = transform.Find("TutorialPresentation");
            if (existing != null) _presentation = existing.gameObject;
        }
        if (_presentation != null)
            DestroyImmediate(_presentation);

        ClearAuthoredReferences();
        EnsureAuthoredHierarchy();
        BindAuthoredHierarchy();
        WireControls();
        SetupTutorialToggle(startExpanded: true);
    }

    private void PrepareRoot()
    {
        RectTransform rt = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private void ClearAuthoredReferences()
    {
        _presentation = null;
        _bubble = null;
        _counterText = null;
        _titleText = null;
        _msgText = null;
        _hintPanel = null;
        _hintText = null;
        _nextBtn = null;
        _nextBtnLabel = null;
        _skipBtn = null;
        _panelToggle = null;
        _focusFrame = null;
    }

    private void OnDestroy()
    {
        if (scriptingEngine != null && _onFinishedDelegate != null)
            scriptingEngine.OnFinished -= _onFinishedDelegate;
        if (inventory != null && _onItemChangedDelegate != null)
            inventory.OnItemChanged -= _onItemChangedDelegate;
    }

    // ─────────────────────────────────────────────────────────────
    #region Định nghĩa các bước

    private void DefineSteps()
    {
        _steps = new List<Step>
        {
            // ── Bước 0: Chào mừng ────────────────────────────────
            new Step
            {
                title = "CHÀO MỪNG ĐẾN CODEFARM",
                message =
                    "Bạn là lập trình viên nông trại.\n" +
                    "Viết code để điều khiển Drone\n" +
                    "(chiếc quadcopter trên màn hình)\n" +
                    "tự động hóa công việc canh tác.\n\n" +
                    "Bấm TIẾP THEO để bắt đầu.",
            },

            // ── Bước 1: Giải thích UI ─────────────────────────────
            new Step
            {
                title = "BA VÙNG LÀM VIỆC",
                message =
                    "Màn hình có 3 khu vực:\n\n" +
                    "1. CODE EDITOR (bên phải)\n" +
                    "   Viết lệnh điều khiển Drone tại đây\n\n" +
                    "2. RESOURCE CHIPS (góc trên-trái)\n" +
                    "   Tài nguyên bạn đã thu thập\n\n" +
                    "3. OUTPUT (trong Code Editor)\n" +
                    "   Kết quả chạy script và lỗi",
                focus = TutorialFocus.Workspace,
            },

            // ── Bước 2: Chạy script lần đầu ──────────────────────
            new Step
            {
                title = "CHẠY SCRIPT ĐẦU TIÊN",
                message =
                    "Code mẫu đã có trong editor.\n" +
                    "Bấm nút RUN để Drone\n" +
                    "thực hiện các lệnh.\n\n" +
                    "Quan sát Drone di chuyển!",
                code =
                    "# Lenh dau tien cua ban!\n" +
                    "# Drone thuc hien tu tren xuong duoi.\n" +
                    "harvest()\n" +
                    "move(North)\n" +
                    "harvest()\n" +
                    "move(East)\n" +
                    "harvest()\n" +
                    "move(South)",
                condition = () => _scriptRan,
                hint      = "Bấm RUN để tiếp tục",
                focus = TutorialFocus.RunButton,
            },

            // ── Bước 3: Giải thích SEQUENCE ───────────────────────
            new Step
            {
                title = "SEQUENCE / TRÌNH TỰ",
                message =
                    "Drone vừa thực hiện:\n\n" +
                    "harvest()    — Thu hoạch cây\n" +
                    "move(North) — Di chuyển về Bắc\n\n" +
                    "Đây là SEQUENCE (Trình tự):\n" +
                    "Máy tính chạy từng lệnh\n" +
                    "theo thứ tự từ trên xuống.\n\n" +
                    "Đây là nền tảng của mọi chương trình!",
                focus = TutorialFocus.CodeInput,
            },

            // ── Bước 4: Giới thiệu while loop ────────────────────
            new Step
            {
                title = "VÒNG LẶP TỰ ĐỘNG",
                message =
                    "Viết harvest() 100 lần?\n" +
                    "Không! Hãy dùng VÒNG LẶP!\n\n" +
                    "while True:\n" +
                    "    if can_harvest():\n" +
                    "        harvest()\n" +
                    "    move(North)\n\n" +
                    "Code chạy mãi đến khi bấm STOP.\n" +
                    "Code mới đã vào editor. Thử RUN!",
                code =
                    "# Vong lap - chay mai mai!\n" +
                    "while True:\n" +
                    "    if can_harvest():\n" +
                    "        harvest()\n" +
                    "    else:\n" +
                    "        plant(Entities.Grass)\n" +
                    "    move(North)",
                focus = TutorialFocus.CodeInput,
            },

            // ── Bước 5: Thu thập 10 Hay ───────────────────────────
            new Step
            {
                title = "MỤC TIÊU / 10 HAY",
                message =
                    "Nhiệm vụ: Thu thập 10 Hay!\n\n" +
                    "Bấm RUN để vòng lặp chạy.\n" +
                    "Drone sẽ tự động farm cỏ.\n\n" +
                    "Khi đủ 10 Hay, nút Tiếp theo\n" +
                    "sẽ tự động mở khóa.",
                condition = () => _hayAmount >= 10f,
                hint      = "Đang farm — Hay hiện có: {hay}/10",
                focus = TutorialFocus.Resources,
            },

            // ── Bước 6: Kết thúc ──────────────────────────────────
            new Step
            {
                title = "ĐỌC OUTPUT / SỬA LỖI",
                message =
                    "Debugging là một phần của lập trình!\n\n" +
                    "Nếu code bị lỗi, hãy đọc OUTPUT trong Code Editor.\n" +
                    "Dòng lỗi được tô màu trong editor.\n\n" +
                    "Lỗi thường gặp nhất: quên thụt đầu dòng sau while / if.\n" +
                    "Sửa từng lỗi nhỏ là cách lập trình viên học!",
                focus = TutorialFocus.Output,
            },

            new Step
            {
                title = "SẴN SÀNG VÀO LỘ TRÌNH",
                message =
                    "Xuất sắc! Bạn đã nắm được cơ bản!\n\n" +
                    "Những gì bạn học được:\n" +
                    "DONE  Sequence — thứ tự lệnh\n" +
                    "DONE  while True — vòng lặp\n" +
                    "DONE  if / else — điều kiện\n\n" +
                    "Tiếp theo: Chọn Level để\n" +
                    "học FUNCTION, VARIABLE,\n" +
                    "POLYMORPHISM và OOP!",
            },
        };
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Step Logic

    private void ShowStep(int idx)
    {
        if (_steps == null || idx < 0 || idx >= _steps.Count) return;

        _stepIdx = idx;
        var s = _steps[idx];

        _counterText.text = $"{idx + 1:00} / {_steps.Count:00}";
        _titleText.text = s.title;
        _msgText.text = s.message;
        // Keep short contextual steps compact so the farm remains visible,
        // while still reserving enough room for the denser teaching steps.
        LayoutElement bodyLayout = _msgText.GetComponent<LayoutElement>();
        if (bodyLayout != null)
        {
            float availableWidth = Mathf.Max(200f,
                _bubble.GetComponent<RectTransform>().rect.width - UITheme.SpaceMd * 2f);
            float preferredHeight = _msgText.GetPreferredValues(s.message, availableWidth, Mathf.Infinity).y;
            bodyLayout.preferredHeight = Mathf.Clamp(preferredHeight + 6f, 92f, 168f);
        }

        bool hasCondition = s.condition != null;
        bool isLast = idx == _steps.Count - 1;

        // Nút Tiếp theo
        _nextBtn.interactable = !hasCondition;
        _nextBtnLabel.text = isLast ? "VÀO LỘ TRÌNH" : "TIẾP THEO";
        _nextBtn.gameObject.SetActive(!s.autoAdvance);

        // Hint text
        _hintText.color = UITheme.MysteryAmber;
        _hintPanel.SetActive(hasCondition);
        if (hasCondition && s.hint != null)
            _hintText.text = s.hint.Replace("{hay}", ((int)_hayAmount).ToString());

        UpdateFocus(s.focus);

        // Code vào editor
        if (s.code != null)
            SetEditorCode(s.code);

        // Auto advance
        if (s.autoAdvance)
            StartCoroutine(AutoAdvance(s.autoDelay));
    }

    private void Advance()
    {
        int next = _stepIdx + 1;
        if (next >= _steps.Count)
            Finish();
        else
            ShowStep(next);
    }

    private void Finish()
    {
        _bubble.SetActive(false);
        if (_focusFrame != null) _focusFrame.gameObject.SetActive(false);
        PlayerPrefs.SetInt("CF_TutorialDone", 1);
        // Mở khóa Level 1 sau khi hoàn thành tutorial
        if (PlayerPrefs.GetInt("HighestLevel", 0) < 1)
            PlayerPrefs.SetInt("HighestLevel", 1);
        PlayerPrefs.Save();
        SceneLoader.Load("LevelSelect");
    }

    // Polling vòng lặp kiểm tra condition (chạy trong background)
    private IEnumerator ConditionLoop()
    {
        while (true)
        {
            // WaitForSecondsRealtime: không bị đứng nếu Time.timeScale = 0 (khi pause)
            yield return new WaitForSecondsRealtime(0.25f);

            if (_steps == null || _stepIdx >= _steps.Count) break;
            var s = _steps[_stepIdx];
            if (s.condition == null) continue;

            // Cập nhật hint text live
            if (s.hint != null)
                _hintText.text = s.hint.Replace("{hay}", ((int)_hayAmount).ToString());

            // Kiểm tra điều kiện
            if (s.condition.Invoke())
            {
                _nextBtn.interactable = true;
                _hintText.text = "HOÀN THÀNH — bấm TIẾP THEO";
                _hintText.color = UITheme.Success;
            }
        }
    }

    private IEnumerator AutoAdvance(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        Advance();
    }

    private static void SetEditorCode(string code)
    {
        var ui = FindAnyObjectByType<GameUI>();
        if (ui != null && ui.codeInput != null)
            ui.codeInput.text = code;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Build UI

    private TutorialFocus _currentFocus;

    private void EnsureAuthoredHierarchy()
    {
        if (_presentation == null)
        {
            Transform existing = transform.Find("TutorialPresentation");
            if (existing != null) _presentation = existing.gameObject;
        }
        if (_presentation == null) BuildUI();
    }

    private void BindAuthoredHierarchy()
    {
        if (_presentation == null) return;
        _bubble ??= FindDeepChild(_presentation.transform, "TutorialCard")?.gameObject;
        _counterText ??= FindDeepChild(_presentation.transform, "StepCounter")?.GetComponent<TMP_Text>();
        _titleText ??= FindDeepChild(_presentation.transform, "StepTitle")?.GetComponent<TMP_Text>();
        _msgText ??= FindDeepChild(_presentation.transform, "StepBody")?.GetComponent<TMP_Text>();
        Transform hint = FindDeepChild(_presentation.transform, "HintPanel");
        if (_hintPanel == null && hint != null) _hintPanel = hint.gameObject;
        _hintText ??= FindDeepChild(_presentation.transform, "HintText")?.GetComponent<TMP_Text>();
        _nextBtn ??= FindDeepChild(_presentation.transform, "NextButton")?.GetComponent<Button>();
        _nextBtnLabel ??= FindDeepChild(_presentation.transform, "NextLabel")?.GetComponent<TMP_Text>();
        _skipBtn ??= FindDeepChild(_presentation.transform, "SkipButton")?.GetComponent<Button>();
        _focusFrame ??= FindDeepChild(_presentation.transform, "TutorialFocusFrame") as RectTransform;
        Transform toggle = FindDeepChild(_presentation.transform, "ToggleTab_TUTORIAL");
        if (_panelToggle == null && toggle != null)
        {
            _panelToggle = toggle.GetComponent<CollapsiblePanelToggle>() ??
                toggle.gameObject.AddComponent<CollapsiblePanelToggle>();
        }

        if (_bubble != null)
        {
            SetRT(_bubble,
                ancMin: Vector2.zero,
                ancMax: Vector2.zero,
                pivot: Vector2.zero,
                pos: new Vector2(12f, 52f),
                size: new Vector2(280f, 0f));
        }
    }

    private void WireControls()
    {
        if (_nextBtn != null)
        {
            _nextBtn.onClick.RemoveAllListeners();
            _nextBtn.onClick.AddListener(Advance);
            UITheme.StyleButton(_nextBtn, UITheme.DroneCyan, UITheme.Canvas);
        }
        if (_skipBtn != null)
        {
            _skipBtn.onClick.RemoveAllListeners();
            _skipBtn.onClick.AddListener(Finish);
            UITheme.StyleButton(_skipBtn, Color.clear, UITheme.TextSecondary);
        }
    }

    private void SetupTutorialToggle(bool startExpanded)
    {
        if (_panelToggle == null)
        {
            Button toggleButton = CollapsibleUI.CreateToggleTab(
                _presentation.transform, _bubble, "TUTORIAL",
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(12f, 12f), new Vector2(144f, 32f),
                UITheme.Surface, startExpanded);
            toggleButton.gameObject.name = "ToggleTab_TUTORIAL";
            _panelToggle = toggleButton.GetComponent<CollapsiblePanelToggle>();
        }

        Button button = _panelToggle.GetComponent<Button>();
        TMP_Text label = _panelToggle.GetComponentInChildren<TMP_Text>(true);
        _panelToggle.Configure(_bubble, label, "TUTORIAL", expanded =>
        {
            if (_focusFrame != null)
                _focusFrame.gameObject.SetActive(expanded && _currentFocus != TutorialFocus.None);
        });
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(_panelToggle.Toggle);
            UITheme.StyleButton(button, UITheme.Surface, UITheme.TextPrimary);
        }
        _panelToggle.SetExpanded(startExpanded);
    }

    private void BuildUI()
    {
        _presentation = UIRect("TutorialPresentation", transform);
        Stretch(_presentation);

        GameObject focus = UIRect("TutorialFocusFrame", _presentation.transform);
        _focusFrame = focus.GetComponent<RectTransform>();
        // CalculateRelativeRectTransformBounds returns coordinates in the
        // root's local space (origin at the stretched root's centre).
        _focusFrame.anchorMin = _focusFrame.anchorMax = new Vector2(0.5f, 0.5f);
        _focusFrame.pivot = new Vector2(0.5f, 0.5f);
        Image focusImage = focus.AddComponent<Image>();
        focusImage.color = UITheme.WithAlpha(UITheme.DroneCyan, 0.035f);
        focusImage.raycastTarget = false;
        Outline focusOutline = focus.AddComponent<Outline>();
        focusOutline.effectColor = UITheme.WithAlpha(UITheme.DroneCyan, 0.95f);
        focusOutline.effectDistance = new Vector2(2f, -2f);
        focus.SetActive(false);

        // The gameplay workspace owns the right side. The compact tutorial card
        // stays lower-left and its restore tab sits directly below it.
        _bubble = UIRect("TutorialCard", _presentation.transform);
        SetRT(_bubble,
            ancMin: new Vector2(0f, 0f),
            ancMax: new Vector2(0f, 0f),
            pivot: new Vector2(0f, 0f),
            pos: new Vector2(12f, 52f),
            size: new Vector2(280f, 0f));

        Image bubbleBackground = _bubble.AddComponent<Image>();
        bubbleBackground.color = UITheme.Panel;
        bubbleBackground.raycastTarget = true;
        Outline bubbleBorder = _bubble.AddComponent<Outline>();
        bubbleBorder.effectColor = UITheme.Border;
        bubbleBorder.effectDistance = new Vector2(1f, -1f);

        var csf = _bubble.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var vg = _bubble.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(UITheme.SpaceMd, UITheme.SpaceMd, 14, 12);
        vg.spacing = 8f;
        vg.childControlHeight = true;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        // Header row: badge + counter
        var header = UIRect("TutorialHeader", _bubble.transform);
        LE(header, height: 18f);
        var hg = header.AddComponent<HorizontalLayoutGroup>();
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        var badge = MakeTMP(header.transform, "GUIDED START", 9);
        badge.gameObject.name = "TutorialBadge";
        badge.color = UITheme.DroneCyan;
        badge.fontStyle = FontStyles.Bold;
        LE(badge.gameObject, width: 100f);

        _counterText = MakeTMP(header.transform, "01 / 08", 9);
        _counterText.gameObject.name = "StepCounter";
        _counterText.color = UITheme.TextSecondary;
        _counterText.alignment = TextAlignmentOptions.Right;
        _counterText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        // Divider
        var divGO = UIRect("HeaderDivider", _bubble.transform);
        divGO.AddComponent<Image>().color = UITheme.Border;
        LE(divGO, height: 1f);

        _titleText = MakeTMP(_bubble.transform, "CHÀO MỪNG ĐẾN CODEFARM", 16);
        _titleText.gameObject.name = "StepTitle";
        _titleText.color = UITheme.TextPrimary;
        _titleText.fontStyle = FontStyles.Bold;
        _titleText.textWrappingMode = TextWrappingModes.Normal;
        LE(_titleText.gameObject, height: 28f);

        // Message text
        _msgText = MakeTMP(_bubble.transform, "", 13);
        _msgText.gameObject.name = "StepBody";
        _msgText.color = UITheme.TextPrimary;
        _msgText.fontStyle = FontStyles.Normal;
        _msgText.textWrappingMode = TextWrappingModes.Normal;
        LE(_msgText.gameObject, height: 168f);

        // Amber hint block (condition feedback)
        _hintPanel = UIRect("HintPanel", _bubble.transform);
        Image hintBackground = _hintPanel.AddComponent<Image>();
        hintBackground.color = UITheme.WithAlpha(UITheme.MysteryAmber, 0.09f);
        Outline hintOutline = _hintPanel.AddComponent<Outline>();
        hintOutline.effectColor = UITheme.WithAlpha(UITheme.MysteryAmber, 0.7f);
        hintOutline.effectDistance = new Vector2(1f, -1f);
        LE(_hintPanel, height: 42f);

        _hintText = MakeTMP(_hintPanel.transform, "", 11);
        _hintText.gameObject.name = "HintText";
        Stretch(_hintText.gameObject);
        _hintText.rectTransform.offsetMin = new Vector2(10f, 6f);
        _hintText.rectTransform.offsetMax = new Vector2(-10f, -6f);
        _hintText.color = UITheme.MysteryAmber;
        _hintText.alignment = TextAlignmentOptions.Center;
        _hintPanel.SetActive(false);

        // Next button
        var btnGO = UIRect("NextButton", _bubble.transform);
        LE(btnGO, height: 42f);
        var btnImg = btnGO.AddComponent<Image>();
        btnImg.color = UITheme.DroneCyan;
        _nextBtn = btnGO.AddComponent<Button>();
        _nextBtn.targetGraphic = btnImg;
        _nextBtnLabel = MakeTMP(btnGO.transform, "TIẾP THEO", 14);
        _nextBtnLabel.gameObject.name = "NextLabel";
        Stretch(_nextBtnLabel.gameObject);
        _nextBtnLabel.alignment = TextAlignmentOptions.Center;
        _nextBtnLabel.color = UITheme.Canvas;
        _nextBtnLabel.fontStyle = FontStyles.Bold;

        // Skip button
        var skipGO = UIRect("SkipButton", _bubble.transform);
        LE(skipGO, height: 22f);
        skipGO.AddComponent<Image>().color = Color.clear;
        _skipBtn = skipGO.AddComponent<Button>();
        var skipTxt = MakeTMP(skipGO.transform, "BỎ QUA HƯỚNG DẪN", 10);
        skipTxt.gameObject.name = "SkipLabel";
        Stretch(skipTxt.gameObject);
        skipTxt.alignment = TextAlignmentOptions.Center;
        skipTxt.color = UITheme.TextSecondary;
    }

    private void LateUpdate()
    {
        if (_currentFocus != TutorialFocus.None && _focusFrame != null && _focusFrame.gameObject.activeSelf)
            PositionFocusFrame(ResolveFocusTarget(_currentFocus));
    }

    private void UpdateFocus(TutorialFocus focus)
    {
        _currentFocus = focus;
        RectTransform target = ResolveFocusTarget(focus);
        bool visible = focus != TutorialFocus.None && target != null &&
                       _panelToggle != null && _panelToggle.IsExpanded;
        if (_focusFrame == null) return;
        _focusFrame.gameObject.SetActive(visible);
        if (visible) PositionFocusFrame(target);
    }

    private RectTransform ResolveFocusTarget(TutorialFocus focus)
    {
        GameUI ui = FindAnyObjectByType<GameUI>();
        if (ui == null) return null;
        return focus switch
        {
            TutorialFocus.Workspace => ui.transform.Find("GameplayVerticalSlice/ScriptWorkspace") as RectTransform,
            TutorialFocus.RunButton => ui.runButton != null ? ui.runButton.GetComponent<RectTransform>() : null,
            TutorialFocus.CodeInput => ui.codeInput != null ? ui.codeInput.GetComponent<RectTransform>() : null,
            TutorialFocus.Resources => ui.transform.Find("GameplayVerticalSlice/ResourceChipStrip") as RectTransform,
            TutorialFocus.Output => ui.transform.Find("GameplayVerticalSlice/ScriptWorkspace/IntegratedOutput") as RectTransform,
            _ => null
        };
    }

    private void PositionFocusFrame(RectTransform target)
    {
        if (target == null || _focusFrame == null) return;
        RectTransform root = transform as RectTransform;
        if (root == null) return;
        Canvas.ForceUpdateCanvases();
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, target);
        _focusFrame.anchoredPosition = bounds.center;
        _focusFrame.sizeDelta = new Vector2(bounds.size.x + 16f, bounds.size.y + 16f);
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region UI Factory

    private static GameObject UIRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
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
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = ancMin; rt.anchorMax = ancMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static TMP_Text MakeTMP(Transform parent, string text, int size)
    {
        var go = new GameObject("Txt", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.raycastTarget = false;
        UITheme.Apply(t, size >= 14 ? UITypeStyle.Heading : size <= 10 ? UITypeStyle.Caption : UITypeStyle.Body);
        t.fontSize = size;
        return t;
    }

    private static void LE(GameObject go, float width = -1, float height = -1)
    {
        if (go == null) return;
        var le = go.AddComponent<LayoutElement>();
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
    }

    private static void Stretch(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = rt.anchoredPosition = Vector2.zero;
    }

    #endregion
}

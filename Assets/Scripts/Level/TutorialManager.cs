// ═══════════════════════════════════════════════════════════════
// TutorialManager.cs  –  Hướng dẫn từng bước, tự build UI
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
        public string message;      // nội dung hiển thị trong bubble
        public string code;         // null = không thay code editor
        public Func<bool> condition;    // null = Next button luôn active
        public string hint;         // text hiện khi chờ condition
        //   dùng {hay} trong hint → được thay bằng số Hay hiện tại
        public bool autoAdvance;  // true = tự qua sau delay (không cần bấm)
        public float autoDelay = 3f;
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
    private GameObject _bubble;
    private TMP_Text _counterText;
    private TMP_Text _msgText;
    private TMP_Text _hintText;
    private Button _nextBtn;
    private TMP_Text _nextBtnLabel;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // Full-canvas overlay
        var rt = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        BuildUI();

        // Tab đóng/mở bubble hướng dẫn - đặt góc trên-phải để không đụng
        // Run/Stop button (dưới) và CodeInput (trái). Mặc định MỞ (true)
        // vì đây là hướng dẫn chính cho người chơi lần đầu.
        CollapsibleUI.CreateToggleTab(
            transform, _bubble, "Hướng dẫn",
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
            new Vector2(-10, -10), new Vector2(140, 32),
            new Color(0.20f, 0.45f, 0.65f),
            startExpanded: true);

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
                message =
                    "Chào mừng đến CodeFarm! \n\n" +
                    "Bạn là lập trình viên nông trại.\n" +
                    "Viết code để điều khiển Drone\n" +
                    "(chiếc quadcopter trên màn hình)\n" +
                    "tự động hóa công việc canh tác.\n\n" +
                    "Bấm Tiếp theo để bắt đầu →",
            },

            // ── Bước 1: Giải thích UI ─────────────────────────────
            new Step
            {
                message =
                    " Màn hình có 3 khu vực:\n\n" +
                    "1. CODE EDITOR (góc trái)\n" +
                    "   Viết lệnh điều khiển Drone tại đây\n\n" +
                    "2. INVENTORY (góc trên)\n" +
                    "   Tài nguyên bạn đã thu thập\n\n" +
                    "3. LOG (dưới cùng)\n" +
                    "   Kết quả chạy script và lỗi",
            },

            // ── Bước 2: Chạy script lần đầu ──────────────────────
            new Step
            {
                message =
                    "▶ Chạy script đầu tiên!\n\n" +
                    "Code mẫu đã có trong editor.\n" +
                    "Bấm nút RUN ▶ để Drone\n" +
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
                hint      = "→ Bấm nút RUN ▶ để tiếp tục",
            },

            // ── Bước 3: Giải thích SEQUENCE ───────────────────────
            new Step
            {
                message =
                    " Drone vừa thực hiện:\n\n" +
                    "harvest()    → Thu hoạch cây\n" +
                    "move(North) → Di chuyển về Bắc\n\n" +
                    "Đây là SEQUENCE (Trình tự):\n" +
                    "Máy tính chạy từng lệnh\n" +
                    "theo thứ tự từ trên xuống.\n\n" +
                    "Đây là nền tảng của mọi chương trình!",
            },

            // ── Bước 4: Giới thiệu while loop ────────────────────
            new Step
            {
                message =
                    " Viết harvest() 100 lần?\n" +
                    "Không! Hãy dùng VÒNG LẶP!\n\n" +
                    "while True:\n" +
                    "    if can_harvest():\n" +
                    "        harvest()\n" +
                    "    move(North)\n\n" +
                    "Code chạy mãi đến khi STOP ■\n" +
                    "Code mới đã vào editor. Thử RUN!",
                code =
                    "# Vong lap - chay mai mai!\n" +
                    "while True:\n" +
                    "    if can_harvest():\n" +
                    "        harvest()\n" +
                    "    else:\n" +
                    "        plant(Entities.Grass)\n" +
                    "    move(North)",
            },

            // ── Bước 5: Thu thập 10 Hay ───────────────────────────
            new Step
            {
                message =
                    " Nhiệm vụ: Thu thập 10 Hay!\n\n" +
                    "Bấm RUN để vòng lặp chạy.\n" +
                    "Drone sẽ tự động farm cỏ.\n\n" +
                    "Khi đủ 10 Hay, nút Tiếp theo\n" +
                    "sẽ tự động mở khóa.",
                condition = () => _hayAmount >= 10f,
                hint      = "→ Đang farm... Hay hiện có: {hay}/10",
            },

            // ── Bước 6: Kết thúc ──────────────────────────────────
            new Step
            {
                message =
                    "Debugging là một phần của lập trình!\n\n" +
                    "Nếu code bị lỗi, hãy đọc LOG ở dưới màn hình.\n" +
                    "Dòng lỗi được tô màu trong editor.\n\n" +
                    "Lỗi thường gặp nhất: quên thụt đầu dòng sau while / if.\n" +
                    "Sửa từng lỗi nhỏ là cách lập trình viên học!",
            },

            new Step
            {
                message =
                    " Xuất sắc! Bạn đã nắm được cơ bản!\n\n" +
                    "Những gì bạn học được:\n" +
                    "✓ Sequence – thứ tự lệnh\n" +
                    "✓ while True – vòng lặp\n" +
                    "✓ if / else – điều kiện\n\n" +
                    "Tiếp theo: Chọn Level để\n" +
                    "học FUNCTION, VARIABLE,\n" +
                    "POLYMORPHISM và OOP! ",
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

        _counterText.text = $"Bước {idx + 1} / {_steps.Count}";
        _msgText.text = s.message;

        bool hasCondition = s.condition != null;
        bool isLast = idx == _steps.Count - 1;

        // Nút Tiếp theo
        _nextBtn.interactable = !hasCondition;
        _nextBtnLabel.text = isLast ? "Bắt đầu chơi! →" : "Tiếp theo →";
        _nextBtn.gameObject.SetActive(!s.autoAdvance);

        // Hint text
        _hintText.color = new Color(0.95f, 0.75f, 0.2f); // reset màu vàng
        _hintText.gameObject.SetActive(hasCondition);
        if (hasCondition && s.hint != null)
            _hintText.text = s.hint.Replace("{hay}", ((int)_hayAmount).ToString());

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
                _hintText.text = "✓ Hoàn thành! Bấm Tiếp theo →";
                _hintText.color = new Color(0.3f, 0.9f, 0.3f);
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
        var ui = FindObjectOfType<GameUI>();
        if (ui != null && ui.codeInput != null)
            ui.codeInput.text = code;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Build UI

    private void BuildUI()
    {
        // Bubble anchored bottom-center, width cố định, height tự động
        _bubble = UIRect("TutBubble", transform);
        SetRT(_bubble,
            ancMin: new Vector2(0.5f, 0f),
            ancMax: new Vector2(0.5f, 0f),
            pivot: new Vector2(0.5f, 0f),
            pos: new Vector2(0f, 12f),
            size: new Vector2(380f, 0f));

        _bubble.AddComponent<Image>().color = new Color(0.07f, 0.08f, 0.14f, 0.97f);

        var csf = _bubble.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var vg = _bubble.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(16, 16, 14, 12);
        vg.spacing = 8f;
        vg.childControlHeight = true;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        // Header row: badge + counter
        var header = UIRect("Header", _bubble.transform);
        LE(header, height: 18f);
        var hg = header.AddComponent<HorizontalLayoutGroup>();
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        var badge = MakeTMP(header.transform, "TUTORIAL", 9);
        badge.color = new Color(0.4f, 0.75f, 0.95f);
        LE(badge.gameObject, width: 66f);

        _counterText = MakeTMP(header.transform, "Bước 1/8", 9);
        _counterText.color = new Color(0.5f, 0.5f, 0.65f);
        _counterText.alignment = TextAlignmentOptions.Right;
        _counterText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        // Divider
        var divGO = UIRect("Div", _bubble.transform);
        divGO.AddComponent<Image>().color = new Color(0.25f, 0.28f, 0.38f);
        LE(divGO, height: 1f);

        // Message text
        _msgText = MakeTMP(_bubble.transform, "", 13);
        _msgText.color = Color.white;
        LE(_msgText.gameObject, height: 168f);

        // Hint text (condition feedback)
        _hintText = MakeTMP(_bubble.transform, "", 12);
        _hintText.color = new Color(0.95f, 0.75f, 0.2f);
        _hintText.alignment = TextAlignmentOptions.Center;
        LE(_hintText.gameObject, height: 20f);
        _hintText.gameObject.SetActive(false);

        // Next button
        var btnGO = UIRect("NextBtn", _bubble.transform);
        LE(btnGO, height: 42f);
        var btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.18f, 0.52f, 0.18f);
        _nextBtn = btnGO.AddComponent<Button>();
        _nextBtn.targetGraphic = btnImg;
        _nextBtn.onClick.AddListener(Advance);

        var bc = _nextBtn.colors;
        bc.normalColor = new Color(0.18f, 0.52f, 0.18f);
        bc.highlightedColor = new Color(0.24f, 0.68f, 0.24f);
        bc.pressedColor = new Color(0.12f, 0.36f, 0.12f);
        bc.disabledColor = new Color(0.25f, 0.25f, 0.30f, 0.7f);
        bc.fadeDuration = 0.1f;
        _nextBtn.colors = bc;

        _nextBtnLabel = MakeTMP(btnGO.transform, "Tiếp theo →", 14);
        Stretch(_nextBtnLabel.gameObject);
        _nextBtnLabel.alignment = TextAlignmentOptions.Center;
        _nextBtnLabel.color = Color.white;
        _nextBtnLabel.fontStyle = FontStyles.Bold;

        // Skip button
        var skipGO = UIRect("SkipBtn", _bubble.transform);
        LE(skipGO, height: 22f);
        skipGO.AddComponent<Image>().color = Color.clear;
        var skipBtn = skipGO.AddComponent<Button>();
        skipBtn.onClick.AddListener(Finish);
        var skipTxt = MakeTMP(skipGO.transform, "Bỏ qua tutorial", 10);
        Stretch(skipTxt.gameObject);
        skipTxt.alignment = TextAlignmentOptions.Center;
        skipTxt.color = new Color(0.38f, 0.38f, 0.48f);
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
        t.text = text; t.fontSize = size;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        UITheme.Apply(t);   // dùng font tùy chỉnh nếu đã gán trong UITheme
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

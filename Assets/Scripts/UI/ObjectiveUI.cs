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

public class ObjectiveUI : MonoBehaviour
{
    [Header("References")]
    public LevelManager levelManager;

    // ── Runtime ───────────────────────────────────────────────────
    private GameObject _panel;
    private TMP_Text _titleText;
    private TMP_Text _subtitleText;
    private TMP_Text _timerText;
    private TMP_Text _conceptTag;
    private TMP_Text _lessonHintText;
    private RectTransform _objectiveContent;
    private CollapsiblePanelToggle _panelToggle;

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

    private GameObject _completeOverlay;
    private TMP_Text _completeTitle;
    private TMP_Text _completeMsg;

    private GameObject _timeUpOverlay;
    private TMP_Text _timeUpMsg;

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
        BuildCompleteOverlay();
        BuildTimeUpOverlay();

        // Tab đóng/mở panel objective - tách biệt hoàn toàn khỏi panel chính
        // nên luôn hiển thị được kể cả khi panel đang đóng.
        // Mặc định ĐÓNG (false) để không che code editor ngay khi vào game.
        // Vị trí góc dưới-phải (không đụng CodeInput bên trái, không đụng
        // Research/Inventory ở góc trên-phải).
        _panelToggle = CollapsibleUI.CreateToggleTab(
            transform, _panel, "Bài học",
            new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0),
            new Vector2(-10, 10), new Vector2(140, 32),
            new Color(0.16f, 0.38f, 0.55f),
            startExpanded: false,
            onVisibilityChanged: expanded =>
            {
                if (expanded)
                    UnityEngine.Object.FindAnyObjectByType<ResearchUI>()?.ClosePanel();
            }).GetComponent<CollapsiblePanelToggle>();

        levelManager.OnObjectiveUpdated += OnObjUpdated;
        levelManager.OnLevelComplete += OnLevelComplete;
        levelManager.OnTimeUp += OnTimeUp;
        levelManager.OnTimerUpdated += OnTimerUpdated;
        InitFromLevel(levelManager.CurrentLevel);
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
        // Anchored bottom-right, dịch lên 50px để chừa chỗ cho toggle tab phía dưới.
        // Pivot (1,0) = góc dưới-phải cố định, panel LỚN LÊN THEO HƯỚNG LÊN TRÊN
        // khi ContentSizeFitter tăng chiều cao (không đè lên CodeInput bên trái).
        _panel = UIRect("ObjPanel", transform);
        SetRT(_panel, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0),
              new Vector2(-10, 50), new Vector2(290, 278));

        _panel.AddComponent<Image>().color = new Color(0.07f, 0.08f, 0.13f, 0.93f);

        GameObject header = UIRect("LessonHeader", _panel.transform);
        SetRT(header, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
              Vector2.zero, new Vector2(0, 146));
        VerticalLayoutGroup vg = header.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(8, 8, 8, 8);
        vg.spacing = 2;
        vg.childControlHeight = true;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        GameObject viewport = UIRect("ObjectiveViewport", _panel.transform);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(8, 8);
        viewportRect.offsetMax = new Vector2(-8, -150);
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
        contentLayout.spacing = 4;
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
        _conceptTag.color = new Color(0.3f, 0.8f, 0.9f);
        _conceptTag.alignment = TextAlignmentOptions.Center;
        LE(_conceptTag.gameObject, height: 16);

        // Level title
        _titleText = MakeTMP(header.transform, "Level", 14);
        _titleText.color = new Color(1f, 0.9f, 0.4f);
        _titleText.alignment = TextAlignmentOptions.Center;
        LE(_titleText.gameObject, height: 18);

        _subtitleText = MakeTMP(header.transform, "", 11);
        _subtitleText.color = new Color(0.65f, 0.72f, 0.86f);
        _subtitleText.alignment = TextAlignmentOptions.Center;
        _subtitleText.textWrappingMode = TextWrappingModes.Normal;
        LE(_subtitleText.gameObject, height: 20);

        GameObject hintBox = UIRect("LessonHint", header.transform);
        hintBox.AddComponent<Image>().color = new Color(0.12f, 0.16f, 0.23f);
        LE(hintBox, height: 42);

        _lessonHintText = MakeTMP(hintBox.transform, "", 10);
        _lessonHintText.color = new Color(0.92f, 0.80f, 0.35f);
        _lessonHintText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform hintTextRT = _lessonHintText.rectTransform;
        hintTextRT.anchorMin = Vector2.zero;
        hintTextRT.anchorMax = Vector2.one;
        hintTextRT.offsetMin = new Vector2(7, 5);
        hintTextRT.offsetMax = new Vector2(-7, -5);

        // Timer (ẩn nếu không có time limit)
        _timerText = MakeTMP(header.transform, "", 12);
        _timerText.color = new Color(0.9f, 0.5f, 0.2f);
        _timerText.alignment = TextAlignmentOptions.Center;
        LE(_timerText.gameObject, height: 14);

        // Divider
        GameObject div = UIRect("Divider", header.transform);
        div.AddComponent<Image>().color = new Color(0.3f, 0.3f, 0.4f);
        LE(div, height: 1);

        // Objectives label
        TMP_Text objLabel = MakeTMP(header.transform, "Mục tiêu:", 11);
        objLabel.color = new Color(0.6f, 0.6f, 0.7f);
        LE(objLabel.gameObject, height: 14);
    }

    private void AddObjectiveRow(Objective obj)
    {
        GameObject row = UIRect("Obj_" + obj.type, _objectiveContent);
        row.AddComponent<Image>().color = new Color(0.11f, 0.12f, 0.17f);

        // FIX: bỏ height cố định 44 -> dùng ContentSizeFitter để row TỰ CO
        // GIÃN theo nội dung thật. Trước đây nếu description dài (VD: "Viết
        // script dùng ít nhất 1 hàm def") bị TMP tự xuống 2 dòng, dòng 2 sẽ
        // tràn ra ngoài khung 44px cố định, đè lên progress bar bên dưới.
        ContentSizeFitter rowCsf = row.AddComponent<ContentSizeFitter>();
        rowCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        VerticalLayoutGroup vg2 = row.AddComponent<VerticalLayoutGroup>();
        vg2.padding = new RectOffset(6, 6, 4, 4);
        vg2.spacing = 2;
        // FIX: bật childControlHeight để layout hỏi TMP "cần cao bao nhiêu"
        // (TMP tự báo đúng theo số dòng thực tế), thay vì ép cứng 1 dòng.
        vg2.childControlHeight = true;
        vg2.childControlWidth = true;
        vg2.childForceExpandHeight = false;
        vg2.childForceExpandWidth = true;

        // Description text - KHÔNG set height cố định nữa, để TMP tự tính
        // theo nội dung thực tế (1 dòng hay 2 dòng đều hiển thị đủ, không che)
        TMP_Text desc = MakeTMP(row.transform, obj.description, 11);
        desc.color = Color.white;
        desc.textWrappingMode = TextWrappingModes.Normal;   // đảm bảo xuống dòng thay vì tràn ngang

        // Progress row (bar + text) - vẫn giữ height cố định 16, không đổi
        GameObject progRow = UIRect("ProgRow", row.transform);
        LE(progRow, height: 16);

        HorizontalLayoutGroup hg = progRow.AddComponent<HorizontalLayoutGroup>();
        hg.padding = new RectOffset(0, 0, 0, 0);
        hg.spacing = 4;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        // Bar background
        GameObject barBG = UIRect("BarBG", progRow.transform);
        barBG.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.25f);
        LE(barBG, width: 130);

        // Bar fill – dùng Image.fillAmount thay vì sizeDelta
        // → không cần biết parent rect.width (tránh bug width=0 ở frame đầu)
        GameObject barFill = UIRect("BarFill", barBG.transform);
        Image barFillImg = barFill.AddComponent<Image>();
        // QUAN TRỌNG: Image.Type.Filled cần có sprite, nếu không Unity
        // sẽ BỎ QUA fillAmount và luôn vẽ hình vuông đầy (đây là bug
        // khiến progress bar trông như lúc nào cũng đầy dù số liệu đúng)
        barFillImg.sprite = GetWhiteSprite();
        barFillImg.color = new Color(0.25f, 0.70f, 0.30f);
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
        prog.color = new Color(0.75f, 0.75f, 0.75f);
        prog.alignment = TextAlignmentOptions.MidlineRight;
        LE(prog.gameObject, width: 60);

        _rows.Add(new ObjectiveRow(obj, desc, prog, barFillImg));
    }

    private void BuildCompleteOverlay()
    {
        _completeOverlay = UIRect("CompleteOverlay", transform);
        SetRT(_completeOverlay, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
              Vector2.zero, Vector2.zero);

        // Semi-transparent bg
        Image bg = _completeOverlay.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.7f);

        // Card
        GameObject card = UIRect("Card", _completeOverlay.transform);
        SetRT(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
              new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 330));
        card.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.15f, 0.98f);

        VerticalLayoutGroup vg = card.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(20, 20, 20, 20);
        vg.spacing = 12;
        vg.childControlHeight = true;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        // "Level hoàn thành!" text
        _completeTitle = MakeTMP(card.transform, "✓ Level hoàn thành!", 22);
        _completeTitle.color = new Color(0.3f, 0.9f, 0.4f);
        _completeTitle.alignment = TextAlignmentOptions.Center;
        LE(_completeTitle.gameObject, height: 36);

        // Concept learned
        _completeMsg = MakeTMP(card.transform, "", 13);
        _completeMsg.color = new Color(0.8f, 0.8f, 0.9f);
        _completeMsg.alignment = TextAlignmentOptions.Center;
        LE(_completeMsg.gameObject, height: 130);

        // Buttons
        GameObject btnRow = UIRect("BtnRow", card.transform);
        LE(btnRow, height: 44);

        HorizontalLayoutGroup hg = btnRow.AddComponent<HorizontalLayoutGroup>();
        hg.spacing = 10;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        MakeButton(btnRow.transform, "Chơi lại", new Color(0.3f, 0.4f, 0.6f), () => levelManager?.RestartLevel(), width: 100);
        MakeButton(btnRow.transform, "Bài tiếp theo", new Color(0.2f, 0.6f, 0.2f), () => levelManager?.GoToNextLevel(), width: 130);
        MakeButton(btnRow.transform, "Lộ trình", new Color(0.4f, 0.3f, 0.5f), () => levelManager?.GoToLevelSelect(), width: 100);

        _completeOverlay.SetActive(false);
    }

    // Overlay khi hết giờ - tông khích lệ, KHÔNG phạt nặng (game giáo dục,
    // học sinh cần cảm thấy an toàn khi thử lại chứ không phải "thua cuộc").
    // Tài nguyên/unlock đã tích lũy KHÔNG bị mất - chỉ objective của level
    // hiện tại reset khi bấm Thử lại (qua RestartLevel() có sẵn).
    private void BuildTimeUpOverlay()
    {
        _timeUpOverlay = UIRect("TimeUpOverlay", transform);
        SetRT(_timeUpOverlay, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
              Vector2.zero, Vector2.zero);

        Image bg = _timeUpOverlay.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.7f);

        GameObject card = UIRect("Card", _timeUpOverlay.transform);
        SetRT(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
              new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 230));
        // Nền ngả cam/nâu nhẹ - khác complete (xanh) nhưng không phải đỏ báo động
        card.AddComponent<Image>().color = new Color(0.14f, 0.10f, 0.07f, 0.98f);

        VerticalLayoutGroup vg = card.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(20, 20, 20, 20);
        vg.spacing = 12;
        vg.childControlHeight = true;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        TMP_Text title = MakeTMP(card.transform, "⏱ Hết giờ rồi!", 22);
        title.color = new Color(0.95f, 0.65f, 0.25f);
        title.alignment = TextAlignmentOptions.Center;
        LE(title.gameObject, height: 36);

        _timeUpMsg = MakeTMP(card.transform, "", 13);
        _timeUpMsg.color = new Color(0.85f, 0.85f, 0.9f);
        _timeUpMsg.alignment = TextAlignmentOptions.Center;
        LE(_timeUpMsg.gameObject, height: 55);

        GameObject btnRow = UIRect("BtnRow", card.transform);
        LE(btnRow, height: 44);

        HorizontalLayoutGroup hg = btnRow.AddComponent<HorizontalLayoutGroup>();
        hg.spacing = 10;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        // Không có nút "Level tiếp" - chưa hoàn thành thì không cho qua level mới
        MakeButton(btnRow.transform, "🔄 Thử lại", new Color(0.2f, 0.5f, 0.2f), () => levelManager?.RestartLevel(), width: 150);
        MakeButton(btnRow.transform, "Chọn Level khác", new Color(0.3f, 0.35f, 0.5f), () => levelManager?.GoToLevelSelect(), width: 170);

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

        prog.text = obj.type == ObjectiveType.RunScript
            ? (obj.completed ? "✓" : "—")
            : $"{(int)obj.current}/{(int)obj.targetAmount}";

        // fillAmount: 0.0 → 1.0, không phụ thuộc vào rect.width
        bar.fillAmount = pct;

        bar.color = obj.completed
            ? new Color(0.2f, 0.8f, 0.3f)
            : new Color(0.25f, 0.55f, 0.7f);

        desc.color = obj.completed ? new Color(0.4f, 0.9f, 0.4f) : Color.white;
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
        _timerText.color = secondsLeft <= 10f
            ? new Color(0.95f, 0.30f, 0.25f)
            : new Color(0.90f, 0.50f, 0.20f);
    }

    private void OnLevelComplete(LevelDef def)
    {
        if (_completeOverlay == null) return;
        LevelDef next = LevelData.Get(def.id + 1);
        _completeMsg.text = $"ĐÃ HỌC: {def.conceptTag}\n\n{def.subtitle}";
        _completeMsg.text += next != null
            ? $"\n\nTIẾP THEO: Bài {next.id + 1} — {next.title}"
            : "\n\nBẠN ĐÃ HOÀN THÀNH TOÀN BỘ LỘ TRÌNH!";
        if (!string.IsNullOrEmpty(def.storyLog))
            _completeMsg.text += $"\n\n— LOG PHỤC HỒI —\n{def.storyLog}";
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
        return m > 0 ? $"⏱ {m}:{sec:D2}" : $"⏱ {sec}s";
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
        t.text = text; t.fontSize = size;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        UITheme.Apply(t);   // dùng font tùy chỉnh nếu đã gán trong UITheme
        return t;
    }

    private static void LE(GameObject go, float width = -1, float height = -1)
    {
        LayoutElement le = go.AddComponent<LayoutElement>();
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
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
        txt.color = Color.white;
    }

    #endregion
}

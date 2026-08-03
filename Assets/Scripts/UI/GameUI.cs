// GameUI.cs
// FIX:
//   - Log: chỉ hiện N dòng cuối, không cần ScrollRect
//   - Inventory: 1 TMP_Text duy nhất, chỉ hiện item > 0, không tự phồng to
//   - Code input: multi-line + Tab = 4 spaces
//   - Bỏ ký tự Unicode (▶ ■) → ASCII thường
//   - Unsubscribe OnDestroy tránh duplicate event
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    // ── Code editor ───────────────────────────────────────────
    [Header("Code Editor")]
    public TMP_InputField codeInput;
    public Button runButton;
    public Button stopButton;

    // ── Log output (chỉ cần 1 TMP_Text, KHÔNG cần ScrollRect) ──
    [Header("Log")]
    public TMP_Text logText;
    [Range(2, 20)]
    public int maxLines = 8;    // Số dòng tối đa hiện trong log

    // ── Inventory: 1 TMP_Text duy nhất ───────────────────────
    // FIX: không dùng row prefab nữa → kéo OutputText cũ ra và tạo 1 text mới
    // gán vào slot này. Text sẽ tự update khi items thay đổi.
    [Header("Inventory")]
    public TMP_Text inventoryText;

    // ── Refs ──────────────────────────────────────────────────
    [Header("References")]
    public ScriptingEngine scriptingEngine;
    public InventorySystem inventory;

    // ── Private ───────────────────────────────────────────────
    private readonly Queue<string> _log = new Queue<string>();
    private bool _isSandbox;
    private TMP_Text _farmStatsText;
    private float _nextFarmStatsRefresh;
    private Action _farmStatsChangedDelegate;

    // Bảng lệnh ngắn mở được trong game. Các API Sandbox chỉ hiện sau khi
    // Research tương ứng đã mở, để người học khám phá theo đúng tiến trình.
    private TMP_Text _codeReferenceText;
    private ScrollRect _codeReferenceScroll;
    private UnlockSystem _referenceUnlocks;
    private Action<UnlockType, int> _referenceUnlockDelegate;

    // Lưu delegate để unsubscribe đúng cách (không bị lỡ tay đăng ký
    // 2 lambda khác nhau ở Start()/OnDestroy() rồi -= không hủy được gì).
    private Action<ItemType, float> _invChangedDelegate;

    // ── Highlight dòng lỗi (tự tạo bằng code, không cần setup Inspector) ──
    private Image _errorHighlight;
    private Image _executionHighlight;
    private TMP_Text _runButtonLabel;
    private TMP_Text _stopButtonLabel;


    // ─────────────────────────────────────────────────────────
    private void Start()
    {
        _isSandbox = SceneManager.GetActiveScene().name == "Sandbox";

        // Multi-line code input
        if (codeInput != null)
        {
            codeInput.lineType = TMP_InputField.LineType.MultiLineNewline;
            codeInput.richText = false;

            // FIX: tắt word-wrap - để 1 dòng logic (kết thúc bởi \n) LUÔN
            // khớp với đúng 1 dòng hiển thị. Nếu để word-wrap bật, 1 dòng
            // code dài sẽ tự xuống dòng thành 2+ dòng hiển thị, làm lệch
            // hoàn toàn việc tính vị trí highlight lỗi bên dưới.
            if (codeInput.textComponent != null)
                codeInput.textComponent.textWrappingMode = TextWrappingModes.NoWrap;

            if (string.IsNullOrEmpty(codeInput.text))
                codeInput.text = DefaultCode();
        }

        BuildErrorHighlight();
        BuildExecutionHighlight();
        BuildCodeReferencePanel();
        if (_isSandbox) BuildFarmStatsPanel();

        // FIX: tắt richText trên logText - print() của học sinh có thể
        // chứa ký tự '<' hoặc '>' (vd: print("x < 10")), nếu richText bật
        // TMP sẽ hiểu nhầm thành thẻ định dạng, làm mất chữ hoặc lỗi hiển thị.
        if (logText != null) logText.richText = false;

        if (runButton != null) runButton.onClick.AddListener(OnRun);
        if (stopButton != null) stopButton.onClick.AddListener(OnStop);
        _runButtonLabel = runButton != null ? runButton.GetComponentInChildren<TMP_Text>(true) : null;
        _stopButtonLabel = stopButton != null ? stopButton.GetComponentInChildren<TMP_Text>(true) : null;
        RefreshScriptControls();

        // Script engine events
        if (scriptingEngine != null)
        {
            scriptingEngine.OnError += OnError;
            scriptingEngine.OnFinished += OnFinished;
            scriptingEngine.OnLineExecuting += HighlightExecutionLine;
            // FIX: print() trước đây chỉ vào Debug.Log (Unity Editor only,
            // không ai xem được trên bản WebGL build). Giờ hiện lên log
            // box trong game - công cụ debug cơ bản nhất của lập trình.
            scriptingEngine.OnPrint += OnScriptPrint;
        }

        // Inventory events
        if (inventory != null)
        {
            _invChangedDelegate = (item, amount) => RefreshInventory();
            inventory.OnItemChanged += _invChangedDelegate;
        }

        if (_isSandbox && GameManager.Instance != null)
        {
            _farmStatsChangedDelegate = RefreshFarmStats;
            GameManager.Instance.OnFarmStatsChanged += _farmStatsChangedDelegate;
        }

        TrySubscribeReferenceUnlocks();

        Log("SẴN SÀNG — Bấm RUN CODE để bắt đầu.");
        RefreshInventory();
        RefreshFarmStats();
        RefreshCodeReference();
    }

    private void OnDestroy()
    {
        // FIX: unsubscribe để tránh duplicate khi scene reload
        if (scriptingEngine != null)
        {
            scriptingEngine.OnError -= OnError;
            scriptingEngine.OnFinished -= OnFinished;
            scriptingEngine.OnLineExecuting -= HighlightExecutionLine;
            scriptingEngine.OnPrint -= OnScriptPrint;
        }
        if (inventory != null && _invChangedDelegate != null)
            inventory.OnItemChanged -= _invChangedDelegate;
        if (GameManager.Instance != null && _farmStatsChangedDelegate != null)
            GameManager.Instance.OnFarmStatsChanged -= _farmStatsChangedDelegate;
        if (_referenceUnlocks != null && _referenceUnlockDelegate != null)
            _referenceUnlocks.OnUnlockChanged -= _referenceUnlockDelegate;
    }

    // ── Tab key ───────────────────────────────────────────────
    private void Update()
    {
        TrySubscribeReferenceUnlocks();

        if (codeInput != null && codeInput.isFocused && Input.GetKeyDown(KeyCode.Tab))
        {
            int pos = codeInput.stringPosition;
            codeInput.text = codeInput.text.Insert(pos, "    ");
            codeInput.stringPosition = pos + 4;
            codeInput.caretPosition = pos + 4;
        }

        if (scriptingEngine != null)
        {
            bool running = scriptingEngine.IsRunning;
            RefreshScriptControls();
            if (!running) ClearExecutionHighlight();
        }

        if (_isSandbox && Time.unscaledTime >= _nextFarmStatsRefresh)
        {
            _nextFarmStatsRefresh = Time.unscaledTime + 0.25f;
            RefreshFarmStats();
        }
    }

    // ── Buttons ───────────────────────────────────────────────
    private void OnRun()
    {
        if (scriptingEngine == null || codeInput == null) return;
        SoundManager.Instance.PlayClick();
        ClearErrorHighlight();   // xóa highlight lỗi cũ trước khi chạy lần mới
        ClearExecutionHighlight();
        Log("ĐANG CHẠY — Drone thực thi script.");
        if (_isSandbox) GameManager.Instance?.BeginAutomationBenchmark();
        scriptingEngine.Run(codeInput.text);
    }

    private void OnStop()
    {
        SoundManager.Instance.PlayClick();
        scriptingEngine?.Stop();
        ClearExecutionHighlight();
        if (_isSandbox) GameManager.Instance?.EndAutomationBenchmark();
        Log("ĐÃ DỪNG — Bạn có thể sửa code và chạy lại.");
    }

    private void OnError(string msg)
    {
        ClearExecutionHighlight();
        if (_isSandbox) GameManager.Instance?.EndAutomationBenchmark(false);
        SoundManager.Instance.PlayError();
        Log("LỖI — " + msg);

        // FIX: data số dòng lỗi đã có sẵn trong message ("at line N") từ
        // Lexer/Parser, và giờ cả Runtime error (đã patch ở ScriptInterpreter/
        // ScriptingEngine) - chỉ còn thiếu phần HIỂN THỊ. Trích số dòng và
        // highlight ngay trong CodeInput để học sinh thấy lỗi ở đâu ngay lập tức.
        int line = ExtractLineNumber(msg);
        if (line > 0) HighlightErrorLine(line);
        else ClearErrorHighlight();
    }

    private void OnFinished()
    {
        if (_isSandbox) GameManager.Instance?.EndAutomationBenchmark();
        ClearExecutionHighlight();
        ClearErrorHighlight();   // chạy xong thành công -> xóa highlight lỗi cũ (nếu có)
        Log("HOÀN THÀNH — Script đã chạy xong.");
    }
    // FIX: hiện print() của học sinh trong log box - dùng tiền tố ">> "
    // để phân biệt với thông báo hệ thống ([RUN]/[DONE]/ERR:...)
    private void OnScriptPrint(string msg) => Log(">> " + msg);

    private void RefreshScriptControls()
    {
        bool running = scriptingEngine != null && scriptingEngine.IsRunning;
        if (runButton != null) runButton.interactable = !running;
        if (stopButton != null) stopButton.interactable = running;
        if (_runButtonLabel != null) _runButtonLabel.text = running ? "RUNNING..." : "RUN CODE";
        if (_stopButtonLabel != null) _stopButtonLabel.text = "STOP";
    }

    // ── Log: giữ maxLines dòng cuối, không tràn ──────────────
    private void Log(string msg)
    {
        _log.Enqueue(msg);
        while (_log.Count > maxLines) _log.Dequeue();
        if (logText != null)
            logText.text = string.Join("\n", _log);
    }

    // ── Inventory: chỉ hiện item > 0 ─────────────────────────
    // FIX: không dùng VerticalLayoutGroup/ContentSizeFitter
    // → panel không tự phồng to chiếm màn hình
    private void RefreshInventory()
    {
        if (inventoryText == null || inventory == null) return;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (ItemType item in System.Enum.GetValues(typeof(ItemType)))
        {
            float amt = inventory.Get(item);
            if (amt > 0)
                sb.AppendLine(item.ToString() + ": " + FormatInventoryAmount(amt));
        }
        inventoryText.text = sb.Length > 0 ? sb.ToString().TrimEnd() : "(empty)";
    }

    private static string FormatInventoryAmount(float amount)
    {
        float rounded = Mathf.Round(amount);
        return Mathf.Approximately(amount, rounded)
            ? rounded.ToString("0")
            : amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }

    // ── Code reference ───────────────────────────────────────────
    private void BuildCodeReferencePanel()
    {
        GameObject panel = new GameObject("CodeReferencePanel", typeof(RectTransform));
        panel.transform.SetParent(transform, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.zero;
        panelRect.pivot = Vector2.zero;
        panelRect.anchoredPosition = new Vector2(10f, 50f);
        // Đủ cao cho cả danh sách API cuối game (một số lệnh dài sẽ wrap),
        // nhưng vẫn vừa trong canvas 800×600 của Sandbox.
        panelRect.sizeDelta = new Vector2(320f, 300f);
        panel.AddComponent<Image>().color = new Color(0.07f, 0.08f, 0.12f, 0.96f);

        GameObject viewport = new GameObject("CodeReferenceViewport", typeof(RectTransform));
        viewport.transform.SetParent(panel.transform, false);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(8f, 7f);
        viewportRect.offsetMax = new Vector2(-8f, -7f);
        Image viewportImage = viewport.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        Mask viewportMask = viewport.AddComponent<Mask>();
        viewportMask.showMaskGraphic = false;

        GameObject textObject = new GameObject("CodeReferenceText", typeof(RectTransform));
        textObject.transform.SetParent(viewport.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 10.5f;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        UITheme.Apply(text);
        ContentSizeFitter fitter = textObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _codeReferenceScroll = panel.AddComponent<ScrollRect>();
        _codeReferenceScroll.viewport = viewportRect;
        _codeReferenceScroll.content = textRect;
        _codeReferenceScroll.horizontal = false;
        _codeReferenceScroll.vertical = true;
        _codeReferenceScroll.movementType = ScrollRect.MovementType.Clamped;
        _codeReferenceText = text;

        CollapsibleUI.CreateToggleTab(
            transform, panel, "Code",
            Vector2.zero, Vector2.zero, Vector2.zero,
            new Vector2(10f, 10f),
            new Vector2(115f, 30f),
            new Color(0.33f, 0.40f, 0.70f), false,
            SetCodeReferenceVisible);
    }

    private void SetCodeReferenceVisible(bool visible)
    {
        if (visible && codeInput != null)
        {
            codeInput.DeactivateInputField();
            ClearErrorHighlight();
            ClearExecutionHighlight();
        }

        if (codeInput != null) codeInput.gameObject.SetActive(!visible);
    }

    private void TrySubscribeReferenceUnlocks()
    {
        UnlockSystem desired = GameManager.Instance != null ? GameManager.Instance.unlocks : null;
        if (desired == _referenceUnlocks) return;

        if (_referenceUnlocks != null && _referenceUnlockDelegate != null)
            _referenceUnlocks.OnUnlockChanged -= _referenceUnlockDelegate;

        _referenceUnlocks = desired;
        if (_referenceUnlocks != null)
        {
            _referenceUnlockDelegate = (_, __) => RefreshCodeReference();
            _referenceUnlocks.OnUnlockChanged += _referenceUnlockDelegate;
        }

        RefreshCodeReference();
    }

    private void RefreshCodeReference()
    {
        if (_codeReferenceText == null) return;

        var text = new System.Text.StringBuilder();
        text.AppendLine("<b>CODE QUICK REFERENCE</b>");
        text.AppendLine("<color=#9DCEFF>Syntax</color>  # comment | if condition: | while True: | def name():");
        text.AppendLine("<color=#9DCEFF>Actions</color>  move(North)  harvest()  plant(Entities.Grass)");
        text.AppendLine("             till()  use_item(Items.Water)  clear()");
        text.AppendLine("<color=#9DCEFF>Queries</color>  can_harvest()  can_move(dir)  get_entity_type()");
        text.AppendLine("             get_pos_x() / get_pos_y()  num_items(Items.Hay)");
        text.AppendLine("             num_unlocked(Unlocks.Trees)  measure()  print(value)");
        text.AppendLine();
        text.AppendLine("<b>RESEARCH UNLOCKS</b>");

        if (_referenceUnlocks == null)
        {
            text.Append("Research panel will reveal advanced commands.");
        }
        else
        {
            bool hasAdvancedCommand = false;
            hasAdvancedCommand |= AppendReferenceUnlock(text, UnlockType.Costs,
                "get_cost(target, level=None)");
            hasAdvancedCommand |= AppendReferenceUnlock(text, UnlockType.Watering,
                "use_item(Items.Water) + get_water()");
            hasAdvancedCommand |= AppendReferenceUnlock(text, UnlockType.Fertilizer,
                "use_item(Items.Fertilizer)");
            hasAdvancedCommand |= AppendReferenceUnlock(text, UnlockType.Drones,
                "spawn_drone(worker), get_drone_id(), num_drones()");
            hasAdvancedCommand |= AppendReferenceUnlock(text, UnlockType.Mazes,
                "use_item(Items.WeirdSubstance, n) -> Maze");
            hasAdvancedCommand |= AppendReferenceUnlock(text, UnlockType.Dinosaurs,
                "change_hat(Hats.DinosaurHat) -> Apple / Bone²");
            hasAdvancedCommand |= AppendReferenceUnlock(text, UnlockType.Polyculture,
                "get_companion() -> requested crop + position");
            hasAdvancedCommand |= AppendReferenceUnlock(text, UnlockType.Cactus,
                "measure(dir) + swap(dir) -> sorted chain harvest");

            if (!hasAdvancedCommand)
                text.Append("Buy Research to reveal advanced commands.");
        }

        _codeReferenceText.text = text.ToString();
        if (_codeReferenceScroll != null)
            _codeReferenceScroll.verticalNormalizedPosition = 1f;
    }

    private bool AppendReferenceUnlock(System.Text.StringBuilder text, UnlockType unlock, string command)
    {
        if (_referenceUnlocks == null || !_referenceUnlocks.IsUnlocked(unlock)) return false;
        text.AppendLine("<color=#7FE27F>✓</color> " + command);
        return true;
    }

    private void BuildFarmStatsPanel()
    {
        GameObject panel = new GameObject("FarmStatsPanel", typeof(RectTransform));
        panel.transform.SetParent(transform, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0f);
        panelRect.pivot = new Vector2(1f, 0f);
        panelRect.anchoredPosition = new Vector2(-10f, 50f);
        panelRect.sizeDelta = new Vector2(260f, 180f);
        panel.AddComponent<Image>().color = new Color(0.07f, 0.08f, 0.12f, 0.94f);

        GameObject textObject = new GameObject("FarmStatsText", typeof(RectTransform));
        textObject.transform.SetParent(panel.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 8f);
        textRect.offsetMax = new Vector2(-10f, -8f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 13;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Apply(text);
        _farmStatsText = text;

        CollapsibleUI.CreateToggleTab(
            transform, panel, "Stats",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-10f, 10f), new Vector2(115f, 30f),
            new Color(0.20f, 0.52f, 0.50f), true);
    }

    private void RefreshFarmStats()
    {
        if (!_isSandbox || _farmStatsText == null || GameManager.Instance == null) return;

        GameManager gm = GameManager.Instance;
        float runResources = gm.IsBenchmarkRunning ? gm.CurrentRunResources : gm.LastRunResources;
        float runDuration = gm.IsBenchmarkRunning ? gm.CurrentRunDuration : gm.LastRunDuration;
        float runRate = runDuration > 0f ? runResources / runDuration * 60f : 0f;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("-- FARM STATS --");
        sb.AppendLine($"Farm: {gm.GetWorldSize()}x{gm.GetWorldSize()}");
        if (gm.droneManager != null)
            sb.AppendLine($"Drones: {gm.droneManager.DroneCount}/{gm.droneManager.Capacity}");
        if (gm.mazeManager != null && gm.mazeManager.IsActive)
            sb.AppendLine("Maze: treasure active");
        else if (gm.unlocks != null && gm.unlocks.IsUnlocked(UnlockType.Mazes))
            sb.AppendLine("Maze: WeirdSubstance + mature Bush");
        if (gm.unlocks != null && gm.unlocks.IsUnlocked(UnlockType.Sunflowers))
        {
            string sunflowerState = gm.gridManager != null && gm.gridManager.IsSunflowerBonusSuppressed
                ? "next boost lost"
                : "boost ready";
            sb.AppendLine($"Sunflower: 10+ largest Petals -> 8 Power ({sunflowerState})");
        }
        if (gm.gridManager != null)
        {
            int polycultureMultiplier = Mathf.RoundToInt(gm.gridManager.GetPolycultureMultiplier());
            sb.AppendLine($"Polyculture: companion hit -> {polycultureMultiplier}x yield");
        }
        if (gm.unlocks != null)
        {
            int wateringLevel = gm.unlocks.NumUnlocked(UnlockType.Watering);
            int fertilizerLevel = gm.unlocks.NumUnlocked(UnlockType.Fertilizer);
            if (wateringLevel > 0)
                sb.AppendLine($"Water: {Mathf.Pow(2f, wateringLevel - 1):0} tank / 10s (0.25 each)");
            if (fertilizerLevel > 0)
                sb.AppendLine($"Fertilizer: {Mathf.Pow(2f, fertilizerLevel - 1):0} tank / 10s -> 50% Weird");
        }
        if (gm.unlocks != null && gm.unlocks.IsUnlocked(UnlockType.Pumpkins))
            sb.AppendLine("Pumpkin: full square -> mega yield");
        if (gm.unlocks != null && gm.unlocks.IsUnlocked(UnlockType.Cactus))
            sb.AppendLine("Cactus: measure(dir) + swap(dir)");
        if (gm.dinosaurManager != null && gm.dinosaurManager.IsEquipped)
            sb.AppendLine($"Dinosaur: tail {gm.dinosaurManager.TailLength} -> {gm.dinosaurManager.TailLength * gm.dinosaurManager.TailLength} Bone");
        else if (gm.unlocks != null && gm.unlocks.IsUnlocked(UnlockType.Dinosaurs))
            sb.AppendLine("Dinosaur: change_hat(Hats.DinosaurHat)");
        if (gm.inventory != null && gm.inventory.Get(ItemType.Power) > 0)
            sb.AppendLine($"Power: {gm.inventory.Get(ItemType.Power):0} -> 2x speed / 30 actions");
        if (gm.tradeSystem != null && gm.inventory != null)
        {
            List<ItemStack> coreCost = gm.tradeSystem.GetTradeCost(ItemType.DroneCore);
            if (coreCost != null)
                sb.AppendLine($"Contract: 50 Cactus -> DroneCore ({(gm.inventory.HasEnough(coreCost) ? "ready" : "farm")})");
        }
        sb.AppendLine($"Harvests: {gm.TotalHarvests}");
        sb.AppendLine($"Output: {gm.TotalHarvestedResources:0.#}");
        sb.AppendLine($"Crop variety: {gm.HarvestedCropVariety}");
        sb.AppendLine();

        if (gm.IsBenchmarkRunning)
            sb.AppendLine($"RUNNING {FormatDuration(runDuration)}");
        else if (runDuration > 0f)
            sb.AppendLine($"LAST RUN {FormatDuration(runDuration)}");
        else
            sb.AppendLine("RUN CODE TO BENCHMARK");

        if (runDuration > 0f)
        {
            sb.AppendLine($"Run output: {runResources:0.#}");
            sb.AppendLine($"Run rate: {runRate:0.#}/min");
        }

        if (gm.BestRunRate > 0f)
            sb.AppendLine($"Best rate: {gm.BestRunRate * 60f:0.#}/min");
        else
            sb.Append("Best rate: need 10 output");

        _farmStatsText.text = sb.ToString();
    }

    private static string FormatDuration(float seconds)
    {
        int totalSeconds = Mathf.FloorToInt(seconds);
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    // ─────────────────────────────────────────────────────────
    #region Error line highlight

    // Tạo 1 thanh màu đỏ nhạt, trong suốt, làm con của chính TMP text
    // component bên trong CodeInput. Vì là con của text component, nó
    // TỰ ĐỘNG di chuyển theo khi CodeInput cuộn (scroll) - không cần
    // tính toán scroll offset thủ công.
    private void BuildErrorHighlight()
    {
        if (codeInput == null || codeInput.textComponent == null) return;

        // FIX BUG #1: trước đây parent vào LÀM CON của textComponent -
        // trong Unity UI, con LUÔN vẽ đè lên cha, nên thanh màu che mất
        // chữ thay vì nằm dưới như dự định. Giờ parent làm ANH EM (sibling)
        // với text, đặt NGAY TRƯỚC nó trong thứ tự vẽ -> nằm DƯỚI chữ đúng ý.
        Transform textTransform = codeInput.textComponent.transform;
        Transform parent = textTransform.parent != null ? textTransform.parent : textTransform;

        GameObject go = new GameObject("ErrorLineHighlight", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.SetSiblingIndex(textTransform.GetSiblingIndex());   // ngay trước text

        Image img = go.AddComponent<Image>();
        img.color = new Color(0.85f, 0.20f, 0.20f, 0.30f);  // đỏ nhạt
        img.raycastTarget = false;   // không chặn click / gõ phím

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);

        _errorHighlight = img;
        _errorHighlight.gameObject.SetActive(false);
    }

    private void BuildExecutionHighlight()
    {
        if (codeInput == null || codeInput.textComponent == null) return;

        Transform textTransform = codeInput.textComponent.transform;
        Transform parent = textTransform.parent != null ? textTransform.parent : textTransform;

        GameObject go = new GameObject("ExecutionLineHighlight", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.SetSiblingIndex(textTransform.GetSiblingIndex());

        Image image = go.AddComponent<Image>();
        image.color = new Color(0.20f, 0.62f, 0.95f, 0.26f);
        image.raycastTarget = false;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);

        _executionHighlight = image;
        _executionHighlight.gameObject.SetActive(false);
    }

    /// <summary>
    /// Highlight dòng lỗi trong CodeInput. lineNumber là 1-indexed, khớp
    /// với cách ScriptLexer/ScriptParser/ScriptInterpreter đếm dòng.
    /// </summary>
    private void HighlightErrorLine(int lineNumber)
    {
        if (codeInput == null) return;

        // FIX BUG #2: TMP_InputField chỉ HIỆN con trỏ và TỰ CUỘN vào tầm
        // nhìn khi field đang được focus. Lúc lỗi xảy ra, focus đang ở nút
        // Run (vừa bấm xong) chứ không phải ở CodeInput, nên set caretPosition
        // suông trước đây KHÔNG có tác dụng nhìn thấy được. Phải chủ động
        // kích hoạt field trước.
        codeInput.ActivateInputField();
        codeInput.Select();

        int charIndex = GetCharIndexForLine(codeInput.text, lineNumber);
        if (charIndex >= 0)
        {
            // FIX BUG #3: ActivateInputField() mặc định CHỌN HẾT toàn bộ
            // text khi focus (giống hành vi "select all on focus" thường
            // thấy). Trước đây chỉ set caretPosition/stringPosition KHÔNG
            // đủ để hủy vùng chọn đó - điểm neo (anchor) cũ vẫn còn, khiến
            // cả đoạn code bị bôi xanh thay vì chỉ 1 dòng. Phải set CẢ
            // anchor VÀ focus về CÙNG 1 điểm để đảm bảo không còn selection.
            codeInput.selectionStringAnchorPosition = charIndex;
            codeInput.selectionStringFocusPosition = charIndex;
            codeInput.caretPosition = charIndex;
            codeInput.stringPosition = charIndex;
        }

        // Thanh màu là phần "cộng thêm" trực quan - bọc try/catch vì vị
        // trí chính xác phụ thuộc font-metric của TMP, có thể cần m tinh
        // chỉnh lại số +2f bên dưới nếu lệch nhẹ so với font của m.
        try
        {
            TMP_Text tmp = codeInput.textComponent;
            tmp.ForceMeshUpdate();

            int lineIndex = lineNumber - 1;   // TMP lineInfo 0-indexed
            if (_errorHighlight == null || lineIndex < 0 || lineIndex >= tmp.textInfo.lineCount)
            {
                ClearErrorHighlight();
                return;
            }

            TMP_LineInfo line = tmp.textInfo.lineInfo[lineIndex];
            float top = line.ascender;
            float bottom = line.descender;

            // Vì highlight giờ là SIBLING của text (không phải con), phải
            // tự cộng thêm vị trí HIỆN TẠI của text (do bị cuộn) để 2 bên
            // luôn khớp nhau trong không gian toạ độ của cha chung.
            float textY = tmp.rectTransform.anchoredPosition.y;

            RectTransform rt = _errorHighlight.rectTransform;
            rt.anchoredPosition = new Vector2(0f, textY + top);
            rt.sizeDelta = new Vector2(0f, (top - bottom) + 2f);   // +2f đệm nhẹ

            _errorHighlight.gameObject.SetActive(true);
        }
        catch
        {
            // Không tìm được vị trí chính xác -> bỏ qua thanh màu, con trỏ
            // vẫn đã nhảy đúng dòng ở trên nên vẫn hữu ích.
            ClearErrorHighlight();
        }
    }

    /// <summary>Shows the current primary-Drone statement without stealing
    /// editor focus; the learner can watch a loop advance line by line.</summary>
    private void HighlightExecutionLine(int lineNumber)
    {
        if (codeInput == null || _executionHighlight == null) return;

        try
        {
            TMP_Text tmp = codeInput.textComponent;
            tmp.ForceMeshUpdate();

            int lineIndex = lineNumber - 1;
            if (lineIndex < 0 || lineIndex >= tmp.textInfo.lineCount)
            {
                ClearExecutionHighlight();
                return;
            }

            TMP_LineInfo line = tmp.textInfo.lineInfo[lineIndex];
            float textY = tmp.rectTransform.anchoredPosition.y;
            RectTransform rect = _executionHighlight.rectTransform;
            rect.anchoredPosition = new Vector2(0f, textY + line.ascender);
            rect.sizeDelta = new Vector2(0f, (line.ascender - line.descender) + 2f);
            _executionHighlight.gameObject.SetActive(true);
        }
        catch
        {
            ClearExecutionHighlight();
        }
    }

    private void ClearErrorHighlight()
    {
        if (_errorHighlight != null)
            _errorHighlight.gameObject.SetActive(false);
    }

    private void ClearExecutionHighlight()
    {
        if (_executionHighlight != null)
            _executionHighlight.gameObject.SetActive(false);
    }

    /// <summary>Trích số dòng từ message lỗi dạng "... at line N".</summary>
    private static int ExtractLineNumber(string errorMsg)
    {
        Match match = Regex.Match(errorMsg, @"at line (\d+)");
        int line;
        if (match.Success && int.TryParse(match.Groups[1].Value, out line))
            return line;
        return -1;
    }

    /// <summary>Tìm vị trí ký tự đầu tiên của dòng thứ lineNumber (1-indexed).</summary>
    private static int GetCharIndexForLine(string text, int lineNumber)
    {
        if (string.IsNullOrEmpty(text) || lineNumber <= 1) return 0;

        int currentLine = 1;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                currentLine++;
                if (currentLine == lineNumber) return i + 1;
            }
        }
        return -1;   // không tìm thấy (VD: số dòng vượt quá độ dài code)
    }

    #endregion

    // ── Default code ──────────────────────────────────────────
    private static string DefaultCode() =>
@"while True:
    if can_harvest():
        harvest()
    else:
        plant(Entities.Grass)
    move(North)";
}

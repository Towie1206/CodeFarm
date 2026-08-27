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
    public const float TopRightToolWidth = 34f;
    private const float TopRightToolSpacing = 4f;
    private const float PrimaryWindowWidth = 520f;
    private const float PrimaryWindowHeight = 400f;
    private const float SecondaryWindowWidth = 440f;
    private const float SecondaryWindowHeight = 260f;
    private const float PrimaryHeaderHeight = 30f;
    private const float SecondaryHeaderHeight = 28f;
    private const float CompactCodeFontSize = 13f;
    private const float CompactHeaderFontSize = 11f;
    private const int MaxScriptNameLength = 24;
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
    [Header("Authored Gameplay UI (generated once, editable in Hierarchy)")]
    [SerializeField] private RectTransform _gameplayVerticalSlice;
    [SerializeField] private TMP_Text _farmStatsText;
    [SerializeField] private ScrollRect _farmStatsScroll;
    [SerializeField] private GameObject _farmStatsPanel;
    [SerializeField] private Button _farmStatsToggle;
    private float _nextFarmStatsRefresh;
    private Action _farmStatsChangedDelegate;

    // Bảng lệnh ngắn mở được trong game. Các API Sandbox chỉ hiện sau khi
    // Research tương ứng đã mở, để người học khám phá theo đúng tiến trình.
    [SerializeField] private TMP_Text _codeReferenceText;
    [SerializeField] private ScrollRect _codeReferenceScroll;
    [SerializeField] private GameObject _codeReferencePanel;
    private GameObject _codeReferenceRestoreTab;
    [SerializeField] private RectTransform _scriptWorkspace;
    [SerializeField] private TMP_InputField _primaryScriptNameInput;
    private UnlockSystem _referenceUnlocks;
    private Action<UnlockType, int> _referenceUnlockDelegate;

    // Lưu delegate để unsubscribe đúng cách (không bị lỡ tay đăng ký
    // 2 lambda khác nhau ở Start()/OnDestroy() rồi -= không hủy được gì).
    private Action<ItemType, float> _invChangedDelegate;

    // ── Highlight dòng lỗi (tự tạo bằng code, không cần setup Inspector) ──
    [SerializeField] private Image _errorHighlight;
    [SerializeField] private Image _executionHighlight;
    private TMP_Text _runButtonLabel;
    private TMP_Text _stopButtonLabel;
    [SerializeField] private TMP_Text _editorStatusText;
    [SerializeField] private Image _editorStatusDot;
    [SerializeField] private RectTransform _resourceChipGrid;
    private readonly Dictionary<ItemType, ResourceChip> _resourceChips = new Dictionary<ItemType, ResourceChip>();
    private readonly List<CodeWindowDocument> _codeWindows = new List<CodeWindowDocument>();
    private CodeWindowDocument _primaryCodeWindow;
    private CodeWindowDocument _activeCodeWindow;
    private CodeWindowDocument _runningCodeWindow;
    [SerializeField] private RectTransform _codeWindowLayer;
    [SerializeField] private RectTransform _codeWindowDock;
    [SerializeField] private RectTransform _topRightToolbar;
    [SerializeField] private GameObject _reopenPrimaryButton;
    private bool _researchToolAttached;
    private int _nextCodeWindowId = 2;

    private sealed class CodeWindowDocument
    {
        public int id;
        public bool primary;
        public string displayName;
        public GameObject root;
        public TMP_InputField input;
        public TMP_InputField nameInput;
        public TMP_Text statusText;
        public Image statusDot;
        public Button runButton;
        public TMP_Text runLabel;
        public Image errorHighlight;
        public Image executionHighlight;
        public GameObject restoreTab;
    }

    private sealed class ResourceChip
    {
        public GameObject root;
        public TMP_Text text;
    }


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

        BuildGameplayVerticalSlice();
        BuildErrorHighlight();
        BuildExecutionHighlight();
        BuildCodeWindowSystem();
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

    /// <summary>
    /// Materializes the static gameplay UI into the scene so designers can see
    /// and edit it before entering Play Mode. Runtime calls bind to these same
    /// objects; only data-driven rows and additional code windows stay dynamic.
    /// </summary>
    [ContextMenu("Authoring/Build Gameplay UI Hierarchy")]
    public void BuildAuthoredHierarchy()
    {
        if (Application.isPlaying) return;
        _isSandbox = SceneManager.GetActiveScene().name == "Sandbox";
        _codeWindows.Clear();
        _resourceChips.Clear();

        BuildGameplayVerticalSlice();
        BuildErrorHighlight();
        BuildExecutionHighlight();
        BuildCodeWindowSystem();
        BuildCodeReferencePanel();
        if (_isSandbox) BuildFarmStatsPanel();
    }

    public RectTransform AuthoredTopRightToolbar => _topRightToolbar;

    /// <summary>
    /// Re-homes the scene-authored controls into one responsive gameplay workspace.
    /// The original references and listeners stay intact; only presentation changes.
    /// </summary>
    private void BuildGameplayVerticalSlice()
    {
        Transform existing = transform.Find("GameplayVerticalSlice");
        if (existing != null)
        {
            _gameplayVerticalSlice = existing as RectTransform;
            if (_scriptWorkspace == null)
                _scriptWorkspace = existing.Find("ScriptWorkspace") as RectTransform;
            if (_resourceChipGrid == null)
                _resourceChipGrid = existing.Find("ResourceChipStrip") as RectTransform;
            RebindResourceChips();
            if (inventoryText != null) inventoryText.gameObject.SetActive(false);
            if (logText != null &&
                (string.IsNullOrWhiteSpace(logText.text) || logText.text == "New Text"))
            {
                logText.text = "SYSTEM READY — output sẽ xuất hiện tại đây.";
            }
            ApplyCompactPrimaryWorkspaceLayout();
            return;
        }

        GameObject hud = UIRect("GameplayVerticalSlice", transform);
        RectTransform hudRect = hud.GetComponent<RectTransform>();
        _gameplayVerticalSlice = hudRect;
        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.offsetMin = hudRect.offsetMax = Vector2.zero;
        hud.transform.SetAsFirstSibling();

        BuildResourceChipStrip(hud.transform);

        GameObject editorShell = UIRect("ScriptWorkspace", hud.transform);
        RectTransform shellRect = editorShell.GetComponent<RectTransform>();
        _scriptWorkspace = shellRect;
        shellRect.anchorMin = shellRect.anchorMax = new Vector2(0f, 1f);
        shellRect.pivot = new Vector2(0f, 1f);
        shellRect.anchoredPosition = new Vector2(16f, -88f);
        shellRect.sizeDelta = new Vector2(PrimaryWindowWidth, PrimaryWindowHeight);
        Image shellImage = editorShell.AddComponent<Image>();
        shellImage.color = UITheme.CodeWindowBody;
        shellImage.raycastTarget = false;
        Outline shellBorder = editorShell.AddComponent<Outline>();
        shellBorder.effectColor = UITheme.CodeWindowBorder;
        shellBorder.effectDistance = new Vector2(1f, -1f);

        GameObject accent = UIRect("WindowAccent", editorShell.transform);
        RectTransform accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(2f, 0f);
        accentRect.anchoredPosition = Vector2.zero;
        Image accentImage = accent.AddComponent<Image>();
        accentImage.color = UITheme.CodeWindowControl;
        accentImage.raycastTarget = false;

        BuildEditorHeader(editorShell.transform);
        LayoutCodeInput(editorShell.transform);
        BuildIntegratedOutput(editorShell.transform);
        LayoutScriptButtons(editorShell.transform);
        ApplyCompactPrimaryWorkspaceLayout();
        SetEditorState("IDLE", UITheme.CodeWindowMuted);
    }

    /// <summary>
    /// Re-applies the compact floating-editor geometry to both newly generated
    /// and already-authored scenes. Keeping this idempotent lets the scene baker
    /// update presentation without replacing gameplay references.
    /// </summary>
    private void ApplyCompactPrimaryWorkspaceLayout()
    {
        if (_scriptWorkspace == null) return;

        _scriptWorkspace.anchorMin = _scriptWorkspace.anchorMax = new Vector2(0f, 1f);
        _scriptWorkspace.pivot = new Vector2(0f, 1f);
        _scriptWorkspace.anchoredPosition = new Vector2(16f, -88f);
        _scriptWorkspace.sizeDelta = new Vector2(PrimaryWindowWidth, PrimaryWindowHeight);
        _scriptWorkspace.localScale = Vector3.one;

        Image workspaceImage = _scriptWorkspace.GetComponent<Image>();
        if (workspaceImage != null) workspaceImage.color = UITheme.CodeWindowBody;
        Outline workspaceBorder = _scriptWorkspace.GetComponent<Outline>() ??
            _scriptWorkspace.gameObject.AddComponent<Outline>();
        workspaceBorder.effectColor = UITheme.CodeWindowBorder;
        workspaceBorder.effectDistance = new Vector2(1f, -1f);

        Transform accent = _scriptWorkspace.Find("WindowAccent") ??
            _scriptWorkspace.Find("DroneCyanAccent");
        if (accent is RectTransform accentRect)
        {
            accent.name = "WindowAccent";
            accentRect.sizeDelta = new Vector2(2f, 0f);
            Image accentImage = accent.GetComponent<Image>();
            if (accentImage != null) accentImage.color = UITheme.CodeWindowControl;
        }

        Transform header = _scriptWorkspace.Find("EditorHeader");
        if (header != null) RestylePrimaryHeader(header);
        LayoutCodeInput(_scriptWorkspace);
        RestyleIntegratedOutput(_scriptWorkspace);
        LayoutScriptButtons(_scriptWorkspace);
    }

    private void RebindResourceChips()
    {
        _resourceChips.Clear();
        if (_resourceChipGrid == null) return;

        for (int i = 0; i < _resourceChipGrid.childCount; i++)
        {
            Transform child = _resourceChipGrid.GetChild(i);
            if (!child.name.StartsWith("Chip_", StringComparison.Ordinal)) continue;
            string itemName = child.name.Substring("Chip_".Length);
            if (!Enum.TryParse(itemName, out ItemType item)) continue;
            TMP_Text text = child.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                _resourceChips[item] = new ResourceChip { root = child.gameObject, text = text };
        }
    }

    private void BuildEditorHeader(Transform parent)
    {
        GameObject header = UIRect("EditorHeader", parent);
        RectTransform rect = header.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, PrimaryHeaderHeight);
        Image image = header.AddComponent<Image>();
        image.color = UITheme.CodeWindowHeader;
        image.raycastTarget = true;

        _primaryScriptNameInput = EnsureScriptNameInput(header.transform, "main",
            new Vector2(0.145f, 0.12f), new Vector2(0.52f, 0.88f));

        GameObject dot = UIRect("StatusDot", header.transform);
        RectTransform dotRect = dot.GetComponent<RectTransform>();
        dotRect.anchorMin = dotRect.anchorMax = new Vector2(0.53f, 0.5f);
        dotRect.pivot = new Vector2(0.5f, 0.5f);
        dotRect.sizeDelta = new Vector2(5f, 5f);
        _editorStatusDot = dot.AddComponent<Image>();
        _editorStatusDot.color = UITheme.CodeWindowControl;
        _editorStatusDot.raycastTarget = false;

        _editorStatusText = CreateText(header.transform, "IDLE", UITypeStyle.Caption);
        RectTransform statusRect = _editorStatusText.rectTransform;
        statusRect.anchorMin = new Vector2(0.55f, 0f);
        statusRect.anchorMax = new Vector2(0.76f, 1f);
        statusRect.offsetMin = Vector2.zero;
        statusRect.offsetMax = new Vector2(-UITheme.SpaceXs, 0f);
        _editorStatusText.alignment = TextAlignmentOptions.MidlineRight;
        _editorStatusText.fontSize = CompactHeaderFontSize;
        _editorStatusText.color = UITheme.CodeWindowMuted;
    }

    private void RestylePrimaryHeader(Transform header)
    {
        if (header == null) return;
        RectTransform headerRect = header as RectTransform;
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, PrimaryHeaderHeight);
        Image headerImage = header.GetComponent<Image>();
        if (headerImage != null) headerImage.color = UITheme.CodeWindowHeader;

        // Remove only the old hard-coded title. Status/button labels are either
        // different text or nested below their own control objects.
        foreach (TMP_Text candidate in header.GetComponentsInChildren<TMP_Text>(true))
        {
            if (candidate.transform.parent != header) continue;
            string value = candidate.text ?? string.Empty;
            if (value.IndexOf("AUTOFARM", StringComparison.OrdinalIgnoreCase) < 0 &&
                value.IndexOf("SCRIPT.01", StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            if (Application.isPlaying) Destroy(candidate.gameObject);
            else DestroyImmediate(candidate.gameObject);
        }

        _primaryScriptNameInput = EnsureScriptNameInput(header, "main",
            new Vector2(0.145f, 0.12f), new Vector2(0.52f, 0.88f));

        if (_editorStatusDot == null)
            _editorStatusDot = header.Find("StatusDot")?.GetComponent<Image>();
        if (_editorStatusDot != null)
        {
            RectTransform dotRect = _editorStatusDot.rectTransform;
            dotRect.anchorMin = dotRect.anchorMax = new Vector2(0.53f, 0.5f);
            dotRect.pivot = new Vector2(0.5f, 0.5f);
            dotRect.sizeDelta = new Vector2(5f, 5f);
            dotRect.anchoredPosition = Vector2.zero;
            _editorStatusDot.color = UITheme.CodeWindowControl;
        }

        if (_editorStatusText != null)
        {
            RectTransform statusRect = _editorStatusText.rectTransform;
            statusRect.anchorMin = new Vector2(0.55f, 0f);
            statusRect.anchorMax = new Vector2(0.76f, 1f);
            statusRect.offsetMin = Vector2.zero;
            statusRect.offsetMax = new Vector2(-UITheme.SpaceXs, 0f);
            _editorStatusText.alignment = TextAlignmentOptions.MidlineRight;
            _editorStatusText.fontSize = CompactHeaderFontSize;
            _editorStatusText.color = UITheme.CodeWindowMuted;
        }
    }

    private static TMP_InputField EnsureScriptNameInput(Transform header, string defaultName,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        Transform existing = header != null ? header.Find("ScriptNameInput") : null;
        TMP_InputField field = existing != null ? existing.GetComponent<TMP_InputField>() : null;
        if (field == null)
        {
            GameObject root = UIRect("ScriptNameInput", header);
            Image background = root.AddComponent<Image>();
            background.color = UITheme.CodeWindowHeader;

            field = root.AddComponent<TMP_InputField>();
            field.targetGraphic = background;

            GameObject viewport = UIRect("TextViewport", root.transform);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(4f, 0f);
            viewportRect.offsetMax = new Vector2(-4f, 0f);
            viewport.AddComponent<RectMask2D>();

            TMP_Text nameText = CreateText(viewport.transform, defaultName, UITypeStyle.Caption);
            nameText.gameObject.name = "NameText";
            RectTransform textRect = nameText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            nameText.alignment = TextAlignmentOptions.MidlineLeft;
            nameText.fontStyle = FontStyles.Bold;
            nameText.raycastTarget = false;

            field.textViewport = viewportRect;
            field.textComponent = nameText;
            field.SetTextWithoutNotify(defaultName);
        }

        RectTransform fieldRect = field.GetComponent<RectTransform>();
        fieldRect.anchorMin = anchorMin;
        fieldRect.anchorMax = anchorMax;
        fieldRect.offsetMin = fieldRect.offsetMax = Vector2.zero;
        fieldRect.localScale = Vector3.one;

        Image fieldBackground = field.targetGraphic as Image ?? field.GetComponent<Image>();
        if (fieldBackground != null)
        {
            fieldBackground.color = UITheme.CodeWindowHeader;
            field.targetGraphic = fieldBackground;
        }

        field.lineType = TMP_InputField.LineType.SingleLine;
        field.contentType = TMP_InputField.ContentType.Standard;
        field.characterValidation = TMP_InputField.CharacterValidation.None;
        field.characterLimit = MaxScriptNameLength;
        field.richText = false;
        field.customCaretColor = true;
        field.caretColor = UITheme.CodeWindowCode;
        field.selectionColor = UITheme.WithAlpha(UITheme.CodeWindowControl, 0.48f);
        field.caretWidth = 1;

        if (field.textComponent != null)
        {
            UITheme.Apply(field.textComponent, UITypeStyle.Caption);
            field.textComponent.fontSize = CompactHeaderFontSize;
            field.textComponent.fontStyle = FontStyles.Bold;
            field.textComponent.color = UITheme.CodeWindowTitle;
            field.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            field.textComponent.textWrappingMode = TextWrappingModes.NoWrap;
            field.textComponent.raycastTarget = false;
        }
        if (string.IsNullOrWhiteSpace(field.text)) field.SetTextWithoutNotify(defaultName);
        return field;
    }

    private void LayoutCodeInput(Transform parent)
    {
        if (codeInput == null) return;
        codeInput.transform.SetParent(parent, false);
        codeInput.transform.SetSiblingIndex(2);

        RectTransform rect = codeInput.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(8f, 90f);
        rect.offsetMax = new Vector2(-8f, -36f);
        rect.localScale = Vector3.one;

        Image background = codeInput.GetComponent<Image>();
        if (background != null) background.color = UITheme.CodeWindowBody;
        codeInput.caretColor = UITheme.CodeWindowTitle;
        codeInput.selectionColor = UITheme.WithAlpha(UITheme.CodeWindowControl, 0.48f);
        codeInput.caretWidth = 2;

        if (codeInput.textComponent != null)
        {
            UITheme.Apply(codeInput.textComponent, UITypeStyle.Code);
            codeInput.textComponent.fontSize = CompactCodeFontSize;
            codeInput.textComponent.color = UITheme.CodeWindowTitle;
            codeInput.textComponent.alignment = TextAlignmentOptions.TopLeft;
            codeInput.textComponent.lineSpacing = 0f;
        }
        if (codeInput.placeholder is TMP_Text placeholder)
        {
            UITheme.Apply(placeholder, UITypeStyle.Code);
            placeholder.fontSize = CompactCodeFontSize;
            placeholder.color = UITheme.WithAlpha(UITheme.CodeWindowMuted, 0.70f);
        }
        ConfigureCodeSyntaxHighlighting(codeInput);
    }

    private static CodeSyntaxHighlighter ConfigureCodeSyntaxHighlighting(TMP_InputField input)
    {
        if (input == null) return null;
        CodeSyntaxHighlighter highlighter = input.GetComponent<CodeSyntaxHighlighter>() ??
            input.gameObject.AddComponent<CodeSyntaxHighlighter>();
        highlighter.Configure(input);
        return highlighter;
    }

    private void BuildIntegratedOutput(Transform parent)
    {
        GameObject output = UIRect("IntegratedOutput", parent);
        RectTransform outputRect = output.GetComponent<RectTransform>();
        outputRect.anchorMin = new Vector2(0f, 0f);
        outputRect.anchorMax = new Vector2(1f, 0f);
        outputRect.pivot = new Vector2(0.5f, 0f);
        outputRect.anchoredPosition = new Vector2(0f, 6f);
        outputRect.sizeDelta = new Vector2(-16f, 78f);
        Image outputImage = output.AddComponent<Image>();
        outputImage.color = UITheme.CodeWindowBody;
        outputImage.raycastTarget = false;

        TMP_Text label = CreateText(output.transform, "OUTPUT  /  LIVE CONSOLE", UITypeStyle.Caption);
        label.gameObject.name = "OutputHeader";
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.sizeDelta = new Vector2(0f, 20f);
        labelRect.offsetMin = new Vector2(UITheme.SpaceSm, labelRect.offsetMin.y);
        labelRect.offsetMax = new Vector2(-UITheme.SpaceSm, labelRect.offsetMax.y);
        label.color = UITheme.CodeWindowCode;
        label.fontStyle = FontStyles.Bold;
        label.fontSize = CompactHeaderFontSize;

        GameObject divider = UIRect("OutputDivider", output.transform);
        RectTransform dividerRect = divider.GetComponent<RectTransform>();
        dividerRect.anchorMin = new Vector2(0f, 1f);
        dividerRect.anchorMax = new Vector2(1f, 1f);
        dividerRect.pivot = new Vector2(0.5f, 1f);
        dividerRect.anchoredPosition = new Vector2(0f, -20f);
        dividerRect.sizeDelta = new Vector2(0f, 1f);
        Image dividerImage = divider.AddComponent<Image>();
        dividerImage.color = UITheme.CodeWindowControl;
        dividerImage.raycastTarget = false;

        if (logText != null)
        {
            logText.transform.SetParent(output.transform, false);
            RectTransform logRect = logText.rectTransform;
            logRect.anchorMin = Vector2.zero;
            logRect.anchorMax = Vector2.one;
            logRect.offsetMin = new Vector2(6f, 5f);
            logRect.offsetMax = new Vector2(-6f, -23f);
            logRect.localScale = Vector3.one;
            UITheme.Apply(logText, UITypeStyle.Caption);
            logText.fontSize = 9f;
            logText.color = UITheme.CodeWindowMuted;
            logText.alignment = TextAlignmentOptions.BottomLeft;
            logText.raycastTarget = false;
            logText.overflowMode = TextOverflowModes.Truncate;
            maxLines = Mathf.Clamp(maxLines, 3, 5);
            if (string.IsNullOrWhiteSpace(logText.text) || logText.text == "New Text")
                logText.text = "SYSTEM READY — output sẽ xuất hiện tại đây.";
        }
    }

    private void RestyleIntegratedOutput(Transform parent)
    {
        Transform output = parent != null ? parent.Find("IntegratedOutput") : null;
        if (output == null) return;

        RectTransform outputRect = output as RectTransform;
        outputRect.anchorMin = new Vector2(0f, 0f);
        outputRect.anchorMax = new Vector2(1f, 0f);
        outputRect.pivot = new Vector2(0.5f, 0f);
        outputRect.anchoredPosition = new Vector2(0f, 6f);
        outputRect.sizeDelta = new Vector2(-16f, 78f);
        Image outputImage = output.GetComponent<Image>();
        if (outputImage != null) outputImage.color = UITheme.CodeWindowBody;

        TMP_Text header = output.Find("OutputHeader")?.GetComponent<TMP_Text>();
        if (header == null)
        {
            foreach (TMP_Text candidate in output.GetComponentsInChildren<TMP_Text>(true))
            {
                if (candidate == logText || !candidate.text.Contains("OUTPUT")) continue;
                header = candidate;
                header.gameObject.name = "OutputHeader";
                break;
            }
        }
        if (header != null)
        {
            RectTransform headerRect = header.rectTransform;
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = Vector2.zero;
            headerRect.sizeDelta = new Vector2(0f, 20f);
            headerRect.offsetMin = new Vector2(6f, headerRect.offsetMin.y);
            headerRect.offsetMax = new Vector2(-6f, headerRect.offsetMax.y);
            UITheme.Apply(header, UITypeStyle.Caption);
            header.fontSize = CompactHeaderFontSize;
            header.fontStyle = FontStyles.Bold;
            header.color = UITheme.CodeWindowCode;
        }

        RectTransform divider = output.Find("OutputDivider") as RectTransform;
        if (divider != null)
        {
            divider.anchorMin = new Vector2(0f, 1f);
            divider.anchorMax = new Vector2(1f, 1f);
            divider.pivot = new Vector2(0.5f, 1f);
            divider.anchoredPosition = new Vector2(0f, -20f);
            divider.sizeDelta = new Vector2(0f, 1f);
            Image dividerImage = divider.GetComponent<Image>();
            if (dividerImage != null) dividerImage.color = UITheme.CodeWindowControl;
        }

        if (logText != null)
        {
            logText.transform.SetParent(output, false);
            RectTransform logRect = logText.rectTransform;
            logRect.anchorMin = Vector2.zero;
            logRect.anchorMax = Vector2.one;
            logRect.offsetMin = new Vector2(6f, 5f);
            logRect.offsetMax = new Vector2(-6f, -23f);
            logRect.localScale = Vector3.one;
            UITheme.Apply(logText, UITypeStyle.Caption);
            logText.fontSize = 9f;
            logText.color = UITheme.CodeWindowMuted;
            logText.alignment = TextAlignmentOptions.BottomLeft;
            logText.raycastTarget = false;
            logText.overflowMode = TextOverflowModes.Truncate;
            maxLines = Mathf.Clamp(maxLines, 3, 5);
        }
    }

    private void LayoutScriptButtons(Transform parent)
    {
        Transform header = parent != null ? parent.Find("EditorHeader") : null;
        if (header == null) return;

        if (runButton != null)
        {
            runButton.transform.SetParent(header, false);
            SetAnchoredRect(runButton.GetComponent<RectTransform>(),
                new Vector2(0.01f, 0.14f), new Vector2(0.07f, 0.86f),
                new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            UITheme.StyleFlatButton(runButton, UITheme.CodeWindowControl, UITheme.CodeWindowTitle);
            TMP_Text label = runButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = ">";
                label.fontSize = CompactHeaderFontSize;
                label.color = UITheme.CodeWindowTitle;
            }
        }

        if (stopButton != null)
        {
            stopButton.transform.SetParent(header, false);
            SetAnchoredRect(stopButton.GetComponent<RectTransform>(),
                new Vector2(0.075f, 0.14f), new Vector2(0.135f, 0.86f),
                new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            UITheme.StyleFlatButton(stopButton, UITheme.CodeWindowControl, UITheme.CodeWindowTitle);
            TMP_Text label = stopButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = "||";
                label.fontSize = CompactHeaderFontSize;
                label.color = UITheme.CodeWindowCode;
            }
        }
    }

    // ── Floating code windows ───────────────────────────────────
    private void BuildCodeWindowSystem()
    {
        if (_scriptWorkspace == null || codeInput == null) return;

        _codeWindowLayer = _scriptWorkspace.parent as RectTransform;
        _primaryCodeWindow = new CodeWindowDocument
        {
            id = 1,
            primary = true,
            displayName = "main",
            root = _scriptWorkspace.gameObject,
            input = codeInput,
            nameInput = _primaryScriptNameInput,
            statusText = _editorStatusText,
            statusDot = _editorStatusDot,
            runButton = runButton,
            errorHighlight = _errorHighlight,
            executionHighlight = _executionHighlight
        };
        _codeWindows.Add(_primaryCodeWindow);
        _activeCodeWindow = _primaryCodeWindow;
        ConfigureScriptNameEditor(_primaryCodeWindow, "main");
        codeInput.onSelect.AddListener(_ => ActivateCodeWindow(_primaryCodeWindow));

        Transform header = _scriptWorkspace.Find("EditorHeader");
        if (header != null)
        {
            ConfigureCodeWindowDrag(header.gameObject, _primaryCodeWindow);
            CreateHeaderButton(header, "-", new Vector2(0.79f, 0.14f), new Vector2(0.87f, 0.86f),
                UITheme.CodeWindowControl, UITheme.CodeWindowTitle,
                () => MinimizeCodeWindow(_primaryCodeWindow),
                CompactHeaderFontSize, true);
            CreateHeaderButton(header, "X", new Vector2(0.89f, 0.14f), new Vector2(0.98f, 0.86f),
                UITheme.CodeWindowControl, UITheme.CodeWindowTitle,
                () => CloseCodeWindow(_primaryCodeWindow),
                CompactHeaderFontSize, true);
        }

        BuildCodeWindowDock();
        BuildTopRightToolbar();
    }

    private void BuildCodeWindowDock()
    {
        if (_codeWindowLayer == null) return;

        if (_codeWindowDock == null)
            _codeWindowDock = _codeWindowLayer.Find("CodeWindowDock") as RectTransform;
        if (_codeWindowDock != null)
        {
            _codeWindowDock.anchorMin = _codeWindowDock.anchorMax = new Vector2(0.5f, 0f);
            _codeWindowDock.pivot = new Vector2(0.5f, 0f);
            _codeWindowDock.anchoredPosition = new Vector2(0f, 10f);
            _codeWindowDock.sizeDelta = new Vector2(PrimaryWindowWidth, 28f);
            HorizontalLayoutGroup existingLayout = _codeWindowDock.GetComponent<HorizontalLayoutGroup>();
            if (existingLayout != null) existingLayout.spacing = 6f;

            if (_reopenPrimaryButton == null)
            {
                Transform reopen = _codeWindowDock.Find("Dock_PRIMARY_SCRIPT") ??
                    _codeWindowDock.Find("Dock_OPEN SCRIPT.01");
                if (reopen != null) _reopenPrimaryButton = reopen.gameObject;
            }
            if (_reopenPrimaryButton != null)
            {
                _reopenPrimaryButton.name = "Dock_PRIMARY_SCRIPT";
                LayoutElement reopenLayout = _reopenPrimaryButton.GetComponent<LayoutElement>() ??
                    _reopenPrimaryButton.AddComponent<LayoutElement>();
                reopenLayout.preferredWidth = 120f;
                reopenLayout.minWidth = 96f;
                Button reopenButton = _reopenPrimaryButton.GetComponent<Button>();
                if (reopenButton != null)
                {
                    reopenButton.onClick.RemoveAllListeners();
                    reopenButton.onClick.AddListener(() => RestoreCodeWindow(_primaryCodeWindow));
                }
                UpdateRestoreTabLabel(_primaryCodeWindow, _reopenPrimaryButton);
                TMP_Text reopenLabel = _reopenPrimaryButton.GetComponentInChildren<TMP_Text>(true);
                if (reopenLabel != null) reopenLabel.fontSize = CompactHeaderFontSize;
                if (reopenButton != null)
                    UITheme.StyleFlatButton(reopenButton, UITheme.CodeWindowHeader,
                        UITheme.CodeWindowCode);
                _reopenPrimaryButton.SetActive(false);
            }
            _codeWindowDock.gameObject.SetActive(false);
            return;
        }

        GameObject dock = UIRect("CodeWindowDock", _codeWindowLayer);
        _codeWindowDock = dock.GetComponent<RectTransform>();
        _codeWindowDock.anchorMin = _codeWindowDock.anchorMax = new Vector2(0.5f, 0f);
        _codeWindowDock.pivot = new Vector2(0.5f, 0f);
        _codeWindowDock.anchoredPosition = new Vector2(0f, 10f);
        _codeWindowDock.sizeDelta = new Vector2(PrimaryWindowWidth, 28f);

        HorizontalLayoutGroup layout = dock.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = UITheme.SpaceSm;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = false;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = false;

        _reopenPrimaryButton = CreateDockButton("OPEN main", () => RestoreCodeWindow(_primaryCodeWindow));
        _reopenPrimaryButton.name = "Dock_PRIMARY_SCRIPT";
        UpdateRestoreTabLabel(_primaryCodeWindow, _reopenPrimaryButton);
        _reopenPrimaryButton.SetActive(false);
        dock.SetActive(false);
    }

    private void BuildTopRightToolbar()
    {
        if (_codeWindowLayer == null) return;

        if (_topRightToolbar == null)
            _topRightToolbar = _codeWindowLayer.Find("GameplayTopRightTools") as RectTransform;
        if (_topRightToolbar != null)
        {
            _topRightToolbar.anchorMin = _topRightToolbar.anchorMax = new Vector2(1f, 1f);
            _topRightToolbar.pivot = new Vector2(1f, 1f);
            _topRightToolbar.anchoredPosition = new Vector2(-150f, -10f);
            _topRightToolbar.sizeDelta = new Vector2(
                TopRightToolWidth * 3f + TopRightToolSpacing * 2f, 34f);
            HorizontalLayoutGroup existingLayout = _topRightToolbar
                .GetComponent<HorizontalLayoutGroup>();
            if (existingLayout != null) existingLayout.spacing = TopRightToolSpacing;
            CreateToolbarButton("AddCodeTool", "+", CreateCodeWindow);
            CreateToolbarButton("CodeReferenceTool", "i", ToggleCodeReferenceFromToolbar);
            _topRightToolbar.SetAsLastSibling();
            return;
        }

        GameObject toolbar = UIRect("GameplayTopRightTools", _codeWindowLayer);
        _topRightToolbar = toolbar.GetComponent<RectTransform>();
        _topRightToolbar.anchorMin = _topRightToolbar.anchorMax = new Vector2(1f, 1f);
        _topRightToolbar.pivot = new Vector2(1f, 1f);
        _topRightToolbar.anchoredPosition = new Vector2(-150f, -10f);
        _topRightToolbar.sizeDelta = new Vector2(
            TopRightToolWidth * 3f + TopRightToolSpacing * 2f, 34f);

        HorizontalLayoutGroup layout = toolbar.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = TopRightToolSpacing;
        layout.childAlignment = TextAnchor.MiddleRight;
        layout.childControlHeight = true;
        layout.childControlWidth = false;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = false;

        CreateToolbarButton("AddCodeTool", "+", CreateCodeWindow);
        CreateToolbarButton("CodeReferenceTool", "i", ToggleCodeReferenceFromToolbar);
        toolbar.transform.SetAsLastSibling();
    }

    private Button CreateToolbarButton(string name, string label,
        UnityEngine.Events.UnityAction action)
    {
        Transform existing = _topRightToolbar != null ? _topRightToolbar.Find(name) : null;
        if (existing != null)
        {
            LayoutElement existingElement = existing.GetComponent<LayoutElement>() ??
                existing.gameObject.AddComponent<LayoutElement>();
            existingElement.preferredWidth = TopRightToolWidth;
            existingElement.minWidth = TopRightToolWidth;
            Button existingButton = existing.GetComponent<Button>();
            if (existingButton != null)
            {
                existingButton.onClick.AddListener(action);
                UITheme.StyleFlatButton(existingButton, UITheme.CodeWindowControl,
                    UITheme.CodeWindowTitle);
                TMP_Text existingLabel = existingButton.GetComponentInChildren<TMP_Text>(true);
                if (existingLabel != null)
                {
                    UITheme.Apply(existingLabel, UITypeStyle.Heading);
                    existingLabel.fontStyle = FontStyles.Bold;
                    existingLabel.color = UITheme.CodeWindowTitle;
                    existingLabel.alignment = TextAlignmentOptions.Center;
                }
            }
            return existingButton;
        }

        GameObject root = UIRect(name, _topRightToolbar);
        LayoutElement element = root.AddComponent<LayoutElement>();
        element.preferredWidth = TopRightToolWidth;
        element.minWidth = TopRightToolWidth;
        Image image = root.AddComponent<Image>();
        Button button = root.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        TMP_Text text = CreateText(root.transform, label, UITypeStyle.Heading);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        text.alignment = TextAlignmentOptions.Center;
        UITheme.StyleFlatButton(button, UITheme.CodeWindowControl, UITheme.CodeWindowTitle);
        UITheme.Apply(text, UITypeStyle.Heading);
        text.fontStyle = FontStyles.Bold;
        text.color = UITheme.CodeWindowTitle;
        return button;
    }

    private void ToggleCodeReferenceFromToolbar()
    {
        if (_codeReferencePanel == null) return;
        SetCodeReferenceVisible(!_codeReferencePanel.activeSelf);
    }

    private void TryAttachResearchTool()
    {
        if (_researchToolAttached || _topRightToolbar == null) return;
        ResearchUI research = FindAnyObjectByType<ResearchUI>();
        if (research == null) return;
        _researchToolAttached = research.AttachToggleToToolbar(_topRightToolbar);
        if (_researchToolAttached) _topRightToolbar.SetAsLastSibling();
    }

    private void CreateCodeWindow()
    {
        const int maxWindows = 7;
        if (_codeWindows.Count >= maxWindows)
        {
            Log($"CODE WINDOWS — Tối đa {maxWindows} cửa sổ.");
            return;
        }

        int id = _nextCodeWindowId++;
        GameObject root = UIRect($"ScriptWindow_{id:00}", _codeWindowLayer);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        int cascade = (id - 2) % 5;
        rootRect.anchoredPosition = new Vector2(-140f + cascade * 72f, 180f - cascade * 44f);
        rootRect.sizeDelta = new Vector2(SecondaryWindowWidth, SecondaryWindowHeight);

        Image rootImage = root.AddComponent<Image>();
        rootImage.color = UITheme.CodeWindowBody;
        Outline border = root.AddComponent<Outline>();
        border.effectColor = UITheme.CodeWindowBorder;
        border.effectDistance = new Vector2(1f, -1f);

        GameObject header = UIRect("EditorHeader", root.transform);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, SecondaryHeaderHeight);
        header.AddComponent<Image>().color = UITheme.CodeWindowHeader;

        string defaultName = $"untitled {id:00}";
        TMP_InputField nameInput = EnsureScriptNameInput(header.transform, defaultName,
            new Vector2(0.10f, 0.12f), new Vector2(0.62f, 0.88f));

        GameObject dotObject = UIRect("StatusDot", header.transform);
        RectTransform dotRect = dotObject.GetComponent<RectTransform>();
        dotRect.anchorMin = dotRect.anchorMax = new Vector2(0.65f, 0.5f);
        dotRect.sizeDelta = new Vector2(5f, 5f);
        Image statusDot = dotObject.AddComponent<Image>();
        statusDot.color = UITheme.CodeWindowControl;

        TMP_Text status = CreateText(header.transform, "IDLE", UITypeStyle.Caption);
        SetAnchoredRect(status.rectTransform, new Vector2(0.67f, 0f), new Vector2(0.80f, 1f),
            new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        status.color = UITheme.CodeWindowMuted;
        status.fontSize = CompactHeaderFontSize;

        TMP_InputField input = Instantiate(codeInput.gameObject, root.transform, false)
            .GetComponent<TMP_InputField>();
        input.gameObject.name = $"CodeInput_{id:00}";
        foreach (Transform child in input.GetComponentsInChildren<Transform>(true))
        {
            if (child.gameObject.name == "ErrorLineHighlight" || child.gameObject.name == "ExecutionLineHighlight")
            {
                child.gameObject.SetActive(false);
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }
        }
        RectTransform inputRect = input.GetComponent<RectTransform>();
        inputRect.anchorMin = Vector2.zero;
        inputRect.anchorMax = Vector2.one;
        inputRect.offsetMin = new Vector2(6f, 6f);
        inputRect.offsetMax = new Vector2(-6f, -34f);
        inputRect.localScale = Vector3.one;
        input.text = $"# {defaultName}\n";
        input.readOnly = false;
        Image inputBackground = input.targetGraphic as Image ?? input.GetComponent<Image>();
        if (inputBackground != null)
        {
            inputBackground.color = UITheme.CodeWindowBody;
            input.targetGraphic = inputBackground;
        }
        input.caretColor = UITheme.CodeWindowTitle;
        input.selectionColor = UITheme.WithAlpha(UITheme.CodeWindowControl, 0.48f);
        if (input.textComponent != null)
        {
            UITheme.Apply(input.textComponent, UITypeStyle.Code);
            input.textComponent.fontSize = CompactCodeFontSize;
            input.textComponent.color = UITheme.CodeWindowTitle;
            input.textComponent.textWrappingMode = TextWrappingModes.NoWrap;
            input.textComponent.lineSpacing = 0f;
        }
        ConfigureCodeSyntaxHighlighting(input);

        CodeWindowDocument document = new CodeWindowDocument
        {
            id = id,
            displayName = defaultName,
            root = root,
            input = input,
            nameInput = nameInput,
            statusText = status,
            statusDot = statusDot
        };
        _codeWindows.Add(document);
        ConfigureScriptNameEditor(document, defaultName);
        document.errorHighlight = CreateLineHighlight(input, "ErrorLineHighlight",
            UITheme.WithAlpha(UITheme.Danger, 0.30f));
        document.executionHighlight = CreateLineHighlight(input, "ExecutionLineHighlight",
            UITheme.WithAlpha(UITheme.CodeWindowControl, 0.34f));

        document.runButton = CreateHeaderButton(header.transform, ">",
            new Vector2(0.01f, 0.14f), new Vector2(0.08f, 0.86f),
            UITheme.CodeWindowControl, UITheme.CodeWindowTitle,
            () => ToggleCodeWindowRun(document),
            CompactHeaderFontSize, true);
        document.runLabel = document.runButton.GetComponentInChildren<TMP_Text>(true);
        CreateHeaderButton(header.transform, "-", new Vector2(0.82f, 0.14f), new Vector2(0.89f, 0.86f),
            UITheme.CodeWindowControl, UITheme.CodeWindowTitle,
            () => MinimizeCodeWindow(document),
            CompactHeaderFontSize, true);
        CreateHeaderButton(header.transform, "X", new Vector2(0.91f, 0.14f), new Vector2(0.99f, 0.86f),
            UITheme.CodeWindowControl, UITheme.CodeWindowTitle,
            () => CloseCodeWindow(document),
            CompactHeaderFontSize, true);

        input.onSelect.AddListener(_ => ActivateCodeWindow(document));
        ConfigureCodeWindowDrag(header, document);
        root.AddComponent<UIThemeMotion>().Prepare(rootRect);
        ActivateCodeWindow(document);
        RefreshScriptControls();
    }

    private Button CreateHeaderButton(Transform parent, string label, Vector2 anchorMin,
        Vector2 anchorMax, Color background, Color foreground, UnityEngine.Events.UnityAction action,
        float fontSize = 0f, bool flat = false)
    {
        Transform existing = parent != null ? parent.Find("HeaderButton_" + label) : null;
        if (existing != null)
        {
            RectTransform existingRect = existing as RectTransform;
            existingRect.anchorMin = anchorMin;
            existingRect.anchorMax = anchorMax;
            existingRect.offsetMin = existingRect.offsetMax = Vector2.zero;
            Button existingButton = existing.GetComponent<Button>();
            if (existingButton != null)
            {
                existingButton.onClick.AddListener(action);
                if (flat) UITheme.StyleFlatButton(existingButton, background, foreground);
                else UITheme.StyleButton(existingButton, background, foreground);
                TMP_Text existingLabel = existingButton.GetComponentInChildren<TMP_Text>(true);
                if (existingLabel != null && fontSize > 0f) existingLabel.fontSize = fontSize;
            }
            return existingButton;
        }

        GameObject root = UIRect("HeaderButton_" + label, parent);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Image image = root.AddComponent<Image>();
        Button button = root.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        TMP_Text text = CreateText(root.transform, label, UITypeStyle.Caption);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        text.alignment = TextAlignmentOptions.Center;
        if (flat) UITheme.StyleFlatButton(button, background, foreground);
        else UITheme.StyleButton(button, background, foreground);
        UITheme.Apply(text, UITypeStyle.Caption);
        text.fontStyle = FontStyles.Bold;
        text.color = foreground;
        if (fontSize > 0f) text.fontSize = fontSize;
        return button;
    }

    private GameObject CreateDockButton(string label, UnityEngine.Events.UnityAction action)
    {
        GameObject root = UIRect("Dock_" + label, _codeWindowDock);
        LayoutElement layout = root.AddComponent<LayoutElement>();
        layout.preferredWidth = 120f;
        layout.minWidth = 96f;
        Image image = root.AddComponent<Image>();
        Button button = root.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        TMP_Text text = CreateText(root.transform, label, UITypeStyle.Caption);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        text.alignment = TextAlignmentOptions.Center;
        UITheme.StyleFlatButton(button, UITheme.CodeWindowHeader, UITheme.CodeWindowCode);
        UITheme.Apply(text, UITypeStyle.Caption);
        text.fontStyle = FontStyles.Bold;
        text.color = UITheme.CodeWindowCode;
        text.fontSize = CompactHeaderFontSize;
        return root;
    }

    private void ConfigureScriptNameEditor(CodeWindowDocument document, string fallback)
    {
        if (document?.nameInput == null) return;
        document.nameInput.onSelect.RemoveAllListeners();
        document.nameInput.onEndEdit.RemoveAllListeners();
        document.nameInput.onSelect.AddListener(_ => ActivateCodeWindow(document));
        document.nameInput.onEndEdit.AddListener(value => CommitScriptName(document, value, fallback));
        CommitScriptName(document, document.nameInput.text, fallback);
    }

    private void CommitScriptName(CodeWindowDocument document, string rawName, string fallback)
    {
        if (document == null) return;
        var builder = new System.Text.StringBuilder();
        foreach (char character in rawName ?? string.Empty)
            builder.Append(char.IsControl(character) ? ' ' : character);

        string cleaned = Regex.Replace(builder.ToString(), @"\s+", " ").Trim();
        if (string.IsNullOrEmpty(cleaned)) cleaned = fallback;
        if (cleaned.Length > MaxScriptNameLength)
            cleaned = cleaned.Substring(0, MaxScriptNameLength).TrimEnd();

        string baseName = cleaned;
        int duplicate = 2;
        while (IsScriptNameUsed(cleaned, document))
        {
            string suffix = $" ({duplicate++})";
            int baseLength = Mathf.Max(1, MaxScriptNameLength - suffix.Length);
            string prefix = baseName.Length > baseLength
                ? baseName.Substring(0, baseLength).TrimEnd()
                : baseName;
            cleaned = prefix + suffix;
        }

        document.displayName = cleaned;
        if (document.nameInput != null)
            document.nameInput.SetTextWithoutNotify(cleaned);
        UpdateRestoreTabLabel(document, document.primary ? _reopenPrimaryButton : document.restoreTab);
    }

    private bool IsScriptNameUsed(string candidate, CodeWindowDocument owner)
    {
        foreach (CodeWindowDocument document in _codeWindows)
        {
            if (document == owner || string.IsNullOrEmpty(document.displayName)) continue;
            if (string.Equals(document.displayName, candidate, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static void UpdateRestoreTabLabel(CodeWindowDocument document, GameObject tab)
    {
        if (document == null || tab == null) return;
        TMP_Text label = tab.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.text = document.primary ? $"OPEN {document.displayName}" : document.displayName;
    }

    private void ConfigureCodeWindowDrag(GameObject header, CodeWindowDocument document)
    {
        CodeWindowDragHandle drag = header.GetComponent<CodeWindowDragHandle>() ??
            header.AddComponent<CodeWindowDragHandle>();
        drag.Configure(document.root.GetComponent<RectTransform>(), _codeWindowLayer,
            () => ActivateCodeWindow(document));
    }

    private void ActivateCodeWindow(CodeWindowDocument document)
    {
        if (document == null || document.root == null) return;
        _activeCodeWindow = document;
        document.root.transform.SetAsLastSibling();
        if (_codeWindowDock != null) _codeWindowDock.SetAsLastSibling();
        if (_topRightToolbar != null) _topRightToolbar.SetAsLastSibling();
    }

    private void ToggleCodeWindowRun(CodeWindowDocument document)
    {
        if (scriptingEngine != null && scriptingEngine.IsRunning)
        {
            if (_runningCodeWindow == document) OnStop();
            return;
        }
        RunCodeWindow(document);
    }

    private void MinimizeCodeWindow(CodeWindowDocument document)
    {
        if (document == null || document.root == null) return;
        document.root.SetActive(false);
        if (document.primary)
        {
            document.restoreTab = _reopenPrimaryButton;
            if (_reopenPrimaryButton != null) _reopenPrimaryButton.SetActive(true);
        }
        else if (document.restoreTab == null)
        {
            document.restoreTab = CreateDockButton(document.displayName,
                () => RestoreCodeWindow(document));
            document.restoreTab.name = $"Dock_SCRIPT_{document.id:00}";
        }
        UpdateRestoreTabLabel(document, document.restoreTab);
        RefreshCodeWindowDock();
    }

    private void RestoreCodeWindow(CodeWindowDocument document)
    {
        if (document == null || document.root == null) return;
        if (document.restoreTab != null)
        {
            if (document.primary)
                document.restoreTab.SetActive(false);
            else
                DestroyUiObject(document.restoreTab);
            document.restoreTab = null;
        }
        if (document.primary && _reopenPrimaryButton != null)
            _reopenPrimaryButton.SetActive(false);
        document.root.SetActive(true);
        ActivateCodeWindow(document);
        RefreshCodeWindowDock();
    }

    private void CloseCodeWindow(CodeWindowDocument document)
    {
        if (document == null) return;
        if (_runningCodeWindow == document && scriptingEngine != null && scriptingEngine.IsRunning)
            OnStop();
        if (document.restoreTab != null) DestroyUiObject(document.restoreTab);

        if (document.primary)
        {
            document.restoreTab = null;
            document.root.SetActive(false);
            if (_reopenPrimaryButton != null)
            {
                UpdateRestoreTabLabel(document, _reopenPrimaryButton);
                _reopenPrimaryButton.SetActive(true);
            }
        }
        else
        {
            _codeWindows.Remove(document);
            DestroyUiObject(document.root);
            if (_activeCodeWindow == document) _activeCodeWindow = _primaryCodeWindow;
        }
        RefreshCodeWindowDock();
    }

    private void RefreshCodeWindowDock()
    {
        if (_codeWindowDock == null) return;
        bool hasVisibleButton = false;
        for (int i = 0; i < _codeWindowDock.childCount; i++)
        {
            if (_codeWindowDock.GetChild(i).gameObject.activeSelf)
            {
                hasVisibleButton = true;
                break;
            }
        }
        _codeWindowDock.gameObject.SetActive(hasVisibleButton);
        if (hasVisibleButton) _codeWindowDock.SetAsLastSibling();
    }

    private static void DestroyUiObject(UnityEngine.Object target)
    {
        if (target == null) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(target);
        else UnityEngine.Object.DestroyImmediate(target);
    }

    private void BuildResourceChipStrip(Transform parent)
    {
        GameObject strip = UIRect("ResourceChipStrip", parent);
        RectTransform stripRect = strip.GetComponent<RectTransform>();
        stripRect.anchorMin = stripRect.anchorMax = new Vector2(0f, 1f);
        stripRect.pivot = new Vector2(0f, 1f);
        stripRect.anchoredPosition = new Vector2(12f, -12f);
        stripRect.sizeDelta = new Vector2(430f, 66f);

        GridLayoutGroup grid = strip.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(66f, 29f);
        grid.spacing = new Vector2(5f, 5f);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        grid.constraintCount = 2;
        _resourceChipGrid = stripRect;

        foreach (ItemType item in Enum.GetValues(typeof(ItemType)))
        {
            GameObject chip = UIRect("Chip_" + item, strip.transform);
            Image background = chip.AddComponent<Image>();
            background.color = UITheme.WithAlpha(UITheme.Surface, 0.94f);
            background.raycastTarget = false;

            GameObject accent = UIRect("Accent", chip.transform);
            RectTransform accentRect = accent.GetComponent<RectTransform>();
            accentRect.anchorMin = Vector2.zero;
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(2f, 0f);
            Image accentImage = accent.AddComponent<Image>();
            accentImage.color = ResourceAccent(item);
            accentImage.raycastTarget = false;

            TMP_Text text = CreateText(chip.transform, "", UITypeStyle.Caption);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(7f, 0f);
            textRect.offsetMax = new Vector2(-4f, 0f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.fontSize = 9.5f;
            text.richText = true;

            chip.SetActive(false);
            _resourceChips[item] = new ResourceChip { root = chip, text = text };
        }

        if (inventoryText != null) inventoryText.gameObject.SetActive(false);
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
        TryAttachResearchTool();

        TMP_InputField focusedInput = null;
        foreach (CodeWindowDocument document in _codeWindows)
        {
            if (document.input != null && document.input.isFocused)
            {
                focusedInput = document.input;
                _activeCodeWindow = document;
                break;
            }
        }

        if (focusedInput != null && Input.GetKeyDown(KeyCode.Tab))
        {
            int pos = focusedInput.stringPosition;
            focusedInput.text = focusedInput.text.Insert(pos, "    ");
            focusedInput.stringPosition = pos + 4;
            focusedInput.caretPosition = pos + 4;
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
        RunCodeWindow(_primaryCodeWindow);
    }

    private void RunCodeWindow(CodeWindowDocument document)
    {
        if (scriptingEngine == null || document?.input == null || scriptingEngine.IsRunning) return;
        ActivateCodeWindow(document);
        _runningCodeWindow = document;
        SetCodeWindowState(document, "EXECUTING", UITheme.CodeWindowControl);
        SoundManager.Instance.PlayClick();
        ClearAllCodeHighlights();
        Log($"ĐANG CHẠY — {document.displayName} điều khiển Drone.");
        if (_isSandbox) GameManager.Instance?.BeginAutomationBenchmark();
        scriptingEngine.Run(document.input.text);
    }

    private void OnStop()
    {
        CodeWindowDocument document = _runningCodeWindow ?? _activeCodeWindow;
        SetCodeWindowState(document, "STOPPED", UITheme.CodeWindowMuted);
        SoundManager.Instance.PlayClick();
        scriptingEngine?.Stop();
        ClearExecutionHighlight(document);
        _runningCodeWindow = null;
        if (_isSandbox) GameManager.Instance?.EndAutomationBenchmark();
        Log("ĐÃ DỪNG — Bạn có thể sửa code và chạy lại.");
        RefreshScriptControls();
    }

    private void OnError(string msg)
    {
        CodeWindowDocument document = _runningCodeWindow ?? _activeCodeWindow;
        SetCodeWindowState(document, "ERROR", UITheme.Danger);
        ClearExecutionHighlight(document);
        if (_isSandbox) GameManager.Instance?.EndAutomationBenchmark(false);
        SoundManager.Instance.PlayError();
        Log("LỖI — " + msg);

        // FIX: data số dòng lỗi đã có sẵn trong message ("at line N") từ
        // Lexer/Parser, và giờ cả Runtime error (đã patch ở ScriptInterpreter/
        // ScriptingEngine) - chỉ còn thiếu phần HIỂN THỊ. Trích số dòng và
        // highlight ngay trong CodeInput để học sinh thấy lỗi ở đâu ngay lập tức.
        int line = ExtractLineNumber(msg);
        if (line > 0) HighlightErrorLine(line, document);
        else ClearErrorHighlight(document);
        _runningCodeWindow = null;
    }

    private void OnFinished()
    {
        CodeWindowDocument document = _runningCodeWindow ?? _activeCodeWindow;
        SetCodeWindowState(document, "COMPLETE", UITheme.CodeWindowControl);
        if (_isSandbox) GameManager.Instance?.EndAutomationBenchmark();
        ClearExecutionHighlight(document);
        ClearErrorHighlight(document);   // chạy xong thành công -> xóa highlight lỗi cũ (nếu có)
        _runningCodeWindow = null;
        Log("HOÀN THÀNH — Script đã chạy xong.");
    }
    // FIX: hiện print() của học sinh trong log box - dùng tiền tố ">> "
    // để phân biệt với thông báo hệ thống ([RUN]/[DONE]/ERR:...)
    private void OnScriptPrint(string msg) => Log(">> " + msg);

    private void RefreshScriptControls()
    {
        bool running = scriptingEngine != null && scriptingEngine.IsRunning;
        foreach (CodeWindowDocument document in _codeWindows)
        {
            bool activeRunner = running && document == _runningCodeWindow;
            if (document.runButton != null)
            {
                document.runButton.interactable = document.primary ? !running : (!running || activeRunner);
                if (!document.primary && document.runLabel != null)
                {
                    string desiredLabel = activeRunner ? "||" : ">";
                    if (document.runLabel.text != desiredLabel)
                    {
                        document.runLabel.text = desiredLabel;
                        UITheme.StyleFlatButton(document.runButton,
                            activeRunner ? UITheme.CodeWindowStop : UITheme.CodeWindowControl,
                            UITheme.CodeWindowTitle);
                        UITheme.Apply(document.runLabel, UITypeStyle.Caption);
                        document.runLabel.color = UITheme.CodeWindowTitle;
                    }
                }
            }
            if (document.input != null) document.input.readOnly = running;
        }
        if (stopButton != null) stopButton.interactable = running;
        if (_runButtonLabel != null) _runButtonLabel.text = ">";
        if (_stopButtonLabel != null) _stopButtonLabel.text = "||";
        if (running)
            SetCodeWindowState(_runningCodeWindow, "EXECUTING", UITheme.CodeWindowControl);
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
        if (inventory == null) return;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (ItemType item in System.Enum.GetValues(typeof(ItemType)))
        {
            float amt = inventory.Get(item);
            if (amt > 0)
                sb.AppendLine(item.ToString() + ": " + FormatInventoryAmount(amt));

            if (_resourceChips.TryGetValue(item, out ResourceChip chip))
            {
                chip.root.SetActive(amt > 0f);
                if (amt > 0f)
                {
                    string valueColor = ColorUtility.ToHtmlStringRGB(UITheme.TextPrimary);
                    chip.text.text = $"{ResourceLabel(item)} <color=#{valueColor}><b>{FormatInventoryAmount(amt)}</b></color>";
                }
            }
        }
        if (inventoryText != null)
            inventoryText.text = sb.Length > 0 ? sb.ToString().TrimEnd() : "(empty)";

        if (_resourceChipGrid != null)
            LayoutRebuilder.MarkLayoutForRebuild(_resourceChipGrid);
    }

    private void SetEditorState(string label, Color color)
    {
        if (_editorStatusText != null)
        {
            _editorStatusText.text = label;
            _editorStatusText.color = color;
        }
        if (_editorStatusDot != null) _editorStatusDot.color = color;
    }

    private void SetCodeWindowState(CodeWindowDocument document, string label, Color color)
    {
        if (document?.statusText != null)
        {
            document.statusText.text = label;
            document.statusText.color = color;
        }
        if (document?.statusDot != null) document.statusDot.color = color;

        // The primary header doubles as the global execution indicator.
        if (document != null && !document.primary)
            SetEditorState($"{document.displayName}  {label}", color);
        else if (document != null)
            SetEditorState(label, color);
    }

    private void ClearAllCodeHighlights()
    {
        foreach (CodeWindowDocument document in _codeWindows)
        {
            if (document.errorHighlight != null)
                document.errorHighlight.gameObject.SetActive(false);
            if (document.executionHighlight != null)
                document.executionHighlight.gameObject.SetActive(false);
        }
    }

    private static string ResourceLabel(ItemType item)
    {
        return item switch
        {
            ItemType.Carrot => "CRT",
            ItemType.Pumpkin => "PKN",
            ItemType.Fertilizer => "FERT",
            ItemType.Cactus => "CACT",
            ItemType.WeirdSubstance => "WEIRD",
            ItemType.DroneCore => "CORE",
            _ => item.ToString().ToUpperInvariant()
        };
    }

    private static Color ResourceAccent(ItemType item)
    {
        return item switch
        {
            ItemType.Power => UITheme.DroneCyan,
            ItemType.Gold => UITheme.MysteryAmber,
            ItemType.DroneCore => UITheme.DroneCyan,
            ItemType.Water => new Color32(75, 156, 230, 255),
            ItemType.Fertilizer => UITheme.Success,
            _ => UITheme.WithAlpha(UITheme.Success, 0.78f)
        };
    }

    private static string FormatInventoryAmount(float amount)
    {
        float rounded = Mathf.Round(amount);
        return Mathf.Approximately(amount, rounded)
            ? rounded.ToString("0")
            : amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static TMP_Text CreateText(Transform parent, string value, UITypeStyle style)
    {
        GameObject go = UIRect("Text", parent);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        UITheme.Apply(text, style);
        return text;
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

    private static void SetAnchoredRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null) return;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
    }

    // ── Code reference ───────────────────────────────────────────
    private void BuildCodeReferencePanel()
    {
        if (_codeReferencePanel == null && _codeWindowLayer != null)
        {
            Transform existing = _codeWindowLayer.Find("CodeReferencePanel");
            if (existing != null) _codeReferencePanel = existing.gameObject;
        }
        if (_codeReferencePanel != null)
        {
            if (_codeReferenceText == null)
                _codeReferenceText = FindDeepChild(_codeReferencePanel.transform, "CodeReferenceText")?
                    .GetComponent<TMP_Text>();
            if (_codeReferenceScroll == null)
                _codeReferenceScroll = _codeReferencePanel.GetComponent<ScrollRect>();

            Transform existingHeader = _codeReferencePanel.transform.Find("ReferenceHeader");
            if (existingHeader != null)
            {
                CreateHeaderButton(existingHeader, "-", new Vector2(0.82f, 0.16f), new Vector2(0.90f, 0.84f),
                    UITheme.Surface, UITheme.TextSecondary, MinimizeCodeReference);
                CreateHeaderButton(existingHeader, "X", new Vector2(0.91f, 0.16f), new Vector2(0.99f, 0.84f),
                    UITheme.Surface, UITheme.Danger, () => SetCodeReferenceVisible(false));

                if (_codeWindowLayer != null)
                {
                    CodeWindowDragHandle drag = existingHeader.GetComponent<CodeWindowDragHandle>() ??
                        existingHeader.gameObject.AddComponent<CodeWindowDragHandle>();
                    drag.Configure(_codeReferencePanel.GetComponent<RectTransform>(),
                        _codeWindowLayer, BringCodeReferenceToFront);
                }
            }
            UIThemeMotion motion = _codeReferencePanel.GetComponent<UIThemeMotion>() ??
                _codeReferencePanel.AddComponent<UIThemeMotion>();
            motion.Prepare(_codeReferencePanel.GetComponent<RectTransform>());
            _codeReferencePanel.SetActive(false);
            return;
        }

        GameObject panel = new GameObject("CodeReferencePanel", typeof(RectTransform));
        Transform panelParent = _codeWindowLayer != null ? _codeWindowLayer : transform;
        panel.transform.SetParent(panelParent, false);
        _codeReferencePanel = panel;

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(-180f, -20f);
        panelRect.sizeDelta = new Vector2(420f, 380f);
        panel.AddComponent<Image>().color = UITheme.Panel;
        Outline panelBorder = panel.AddComponent<Outline>();
        panelBorder.effectColor = UITheme.Border;
        panelBorder.effectDistance = new Vector2(1f, -1f);

        GameObject header = UIRect("ReferenceHeader", panel.transform);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, 38f);
        header.AddComponent<Image>().color = UITheme.Surface;

        TMP_Text sectionTitle = CreateText(header.transform,
            "API REFERENCE  /  DISCOVERED COMMANDS", UITypeStyle.Caption);
        RectTransform sectionTitleRect = sectionTitle.rectTransform;
        sectionTitleRect.anchorMin = new Vector2(0.02f, 0f);
        sectionTitleRect.anchorMax = new Vector2(0.78f, 1f);
        sectionTitleRect.offsetMin = new Vector2(UITheme.SpaceSm, 0f);
        sectionTitleRect.offsetMax = Vector2.zero;
        sectionTitle.color = UITheme.MysteryAmber;
        sectionTitle.fontStyle = FontStyles.Bold;

        CreateHeaderButton(header.transform, "-", new Vector2(0.82f, 0.16f), new Vector2(0.90f, 0.84f),
            UITheme.Surface, UITheme.TextSecondary, MinimizeCodeReference);
        CreateHeaderButton(header.transform, "X", new Vector2(0.91f, 0.16f), new Vector2(0.99f, 0.84f),
            UITheme.Surface, UITheme.Danger, () => SetCodeReferenceVisible(false));

        GameObject viewport = new GameObject("CodeReferenceViewport", typeof(RectTransform));
        viewport.transform.SetParent(panel.transform, false);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(UITheme.SpaceSm, UITheme.SpaceSm);
        viewportRect.offsetMax = new Vector2(-UITheme.SpaceSm, -46f);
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
        UITheme.Apply(text, UITypeStyle.Code);
        text.fontSize = 10.5f;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = UITheme.TextPrimary;
        text.textWrappingMode = TextWrappingModes.Normal;
        ContentSizeFitter fitter = textObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _codeReferenceScroll = panel.AddComponent<ScrollRect>();
        _codeReferenceScroll.viewport = viewportRect;
        _codeReferenceScroll.content = textRect;
        _codeReferenceScroll.horizontal = false;
        _codeReferenceScroll.vertical = true;
        _codeReferenceScroll.movementType = ScrollRect.MovementType.Clamped;
        _codeReferenceText = text;

        if (_codeWindowLayer != null)
        {
            CodeWindowDragHandle drag = header.AddComponent<CodeWindowDragHandle>();
            drag.Configure(panelRect, _codeWindowLayer, BringCodeReferenceToFront);
        }
        panel.AddComponent<UIThemeMotion>().Prepare(panelRect);
        panel.SetActive(false);
    }

    private void SetCodeReferenceVisible(bool visible)
    {
        if (_codeReferencePanel == null) return;
        if (_codeReferenceRestoreTab != null)
        {
            DestroyUiObject(_codeReferenceRestoreTab);
            _codeReferenceRestoreTab = null;
        }
        _codeReferencePanel.SetActive(visible);
        if (visible) BringCodeReferenceToFront();
        RefreshCodeWindowDock();
    }

    private void MinimizeCodeReference()
    {
        if (_codeReferencePanel == null) return;
        _codeReferencePanel.SetActive(false);
        if (_codeWindowDock != null && _codeReferenceRestoreTab == null)
            _codeReferenceRestoreTab = CreateDockButton("CODE REFERENCE", () => SetCodeReferenceVisible(true));
        RefreshCodeWindowDock();
    }

    private void BringCodeReferenceToFront()
    {
        if (_codeReferencePanel == null) return;
        _codeReferencePanel.transform.SetAsLastSibling();
        if (_codeWindowDock != null) _codeWindowDock.SetAsLastSibling();
        if (_topRightToolbar != null) _topRightToolbar.SetAsLastSibling();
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
        if (_farmStatsPanel == null)
        {
            Transform existingPanel = transform.Find("FarmStatsPanel");
            if (existingPanel != null) _farmStatsPanel = existingPanel.gameObject;
        }
        if (_farmStatsPanel != null)
        {
            if (_farmStatsText == null)
                _farmStatsText = FindDeepChild(_farmStatsPanel.transform, "FarmStatsText")?
                    .GetComponent<TMP_Text>();
            if (_farmStatsScroll == null)
                _farmStatsScroll = _farmStatsPanel.GetComponent<ScrollRect>();
            if (_farmStatsToggle == null)
            {
                Transform existingToggle = transform.Find("ToggleTab_Stats");
                if (existingToggle != null) _farmStatsToggle = existingToggle.GetComponent<Button>();
            }
            ConfigureFarmStatsToggle();
            return;
        }

        GameObject panel = new GameObject("FarmStatsPanel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(transform, false);
        _farmStatsPanel = panel;

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0f);
        panelRect.pivot = new Vector2(1f, 0f);
        panelRect.anchoredPosition = new Vector2(-10f, 50f);
        panelRect.sizeDelta = new Vector2(340f, 300f);

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = UITheme.Panel;
        Outline panelOutline = panel.GetComponent<Outline>();
        panelOutline.effectColor = UITheme.Border;
        panelOutline.effectDistance = new Vector2(1f, -1f);

        GameObject headerObject = new GameObject("Header", typeof(RectTransform), typeof(Image));
        headerObject.transform.SetParent(panel.transform, false);
        RectTransform headerRect = headerObject.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = Vector2.one;
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.offsetMin = new Vector2(0f, -40f);
        headerRect.offsetMax = Vector2.zero;
        headerObject.GetComponent<Image>().color = UITheme.Editor;

        GameObject titleObject = new GameObject("Title", typeof(RectTransform));
        titleObject.transform.SetParent(headerObject.transform, false);
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = new Vector2(14f, 0f);
        titleRect.offsetMax = new Vector2(-14f, 0f);
        TextMeshProUGUI title = titleObject.AddComponent<TextMeshProUGUI>();
        title.text = "FARM TELEMETRY";
        title.alignment = TextAlignmentOptions.MidlineLeft;
        UITheme.Apply(title, UITypeStyle.Caption);
        title.fontStyle = FontStyles.Bold;
        title.color = UITheme.DroneCyan;

        GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewportObject.transform.SetParent(panel.transform, false);
        RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(12f, 10f);
        viewportRect.offsetMax = new Vector2(-12f, -50f);
        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = UITheme.WithAlpha(UITheme.Surface, 0.36f);
        viewportObject.GetComponent<Mask>().showMaskGraphic = true;

        GameObject textObject = new GameObject("FarmStatsText", typeof(RectTransform));
        textObject.transform.SetParent(viewportObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        UITheme.Apply(text, UITypeStyle.Caption);
        text.fontSize = 11f;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = UITheme.TextPrimary;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.margin = new Vector4(10f, 8f, 10f, 8f);
        ContentSizeFitter fitter = textObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _farmStatsText = text;

        _farmStatsScroll = panel.AddComponent<ScrollRect>();
        _farmStatsScroll.viewport = viewportRect;
        _farmStatsScroll.content = textRect;
        _farmStatsScroll.horizontal = false;
        _farmStatsScroll.vertical = true;
        _farmStatsScroll.movementType = ScrollRect.MovementType.Clamped;
        _farmStatsScroll.scrollSensitivity = 22f;

        Button statsToggle = CollapsibleUI.CreateToggleTab(
            transform, panel, "Stats",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-10f, 10f), new Vector2(132f, 30f),
            UITheme.Surface, false);
        _farmStatsToggle = statsToggle;
        UITheme.StyleButton(statsToggle, UITheme.Surface, UITheme.TextPrimary);
    }

    private void ConfigureFarmStatsToggle()
    {
        if (_farmStatsToggle == null || _farmStatsPanel == null) return;
        CollapsiblePanelToggle toggle = _farmStatsToggle.GetComponent<CollapsiblePanelToggle>() ??
            _farmStatsToggle.gameObject.AddComponent<CollapsiblePanelToggle>();
        TMP_Text label = _farmStatsToggle.GetComponentInChildren<TMP_Text>(true);
        toggle.Configure(_farmStatsPanel, label, "Stats", null);
        toggle.SetExpanded(false);
        UITheme.StyleButton(_farmStatsToggle, UITheme.Surface, UITheme.TextPrimary);
    }

    private void RefreshFarmStats()
    {
        if (!_isSandbox || _farmStatsText == null || GameManager.Instance == null) return;

        GameManager gm = GameManager.Instance;
        float runResources = gm.IsBenchmarkRunning ? gm.CurrentRunResources : gm.LastRunResources;
        float runDuration = gm.IsBenchmarkRunning ? gm.CurrentRunDuration : gm.LastRunDuration;
        float runRate = runDuration > 0f ? runResources / runDuration * 60f : 0f;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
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
        LayoutRebuilder.ForceRebuildLayoutImmediate(_farmStatsText.rectTransform);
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
        if (_errorHighlight == null && codeInput != null)
            _errorHighlight = FindDeepChild(codeInput.transform, "ErrorLineHighlight")?.GetComponent<Image>();
        if (_errorHighlight != null) return;
        _errorHighlight = CreateLineHighlight(codeInput, "ErrorLineHighlight",
            UITheme.WithAlpha(UITheme.Danger, 0.30f));
    }

    private void BuildExecutionHighlight()
    {
        if (_executionHighlight == null && codeInput != null)
            _executionHighlight = FindDeepChild(codeInput.transform, "ExecutionLineHighlight")?.GetComponent<Image>();
        if (_executionHighlight != null)
        {
            _executionHighlight.color = UITheme.WithAlpha(UITheme.CodeWindowControl, 0.34f);
            return;
        }
        _executionHighlight = CreateLineHighlight(codeInput, "ExecutionLineHighlight",
            UITheme.WithAlpha(UITheme.CodeWindowControl, 0.34f));
    }

    private static Image CreateLineHighlight(TMP_InputField input, string name, Color color)
    {
        if (input == null || input.textComponent == null) return null;

        Transform textTransform = input.textComponent.transform;
        Transform parent = textTransform.parent != null ? textTransform.parent : textTransform;
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.SetSiblingIndex(textTransform.GetSiblingIndex());

        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 1f);
        go.SetActive(false);
        return image;
    }

    /// <summary>
    /// Highlight dòng lỗi trong CodeInput. lineNumber là 1-indexed, khớp
    /// với cách ScriptLexer/ScriptParser/ScriptInterpreter đếm dòng.
    /// </summary>
    private void HighlightErrorLine(int lineNumber, CodeWindowDocument document = null)
    {
        document ??= _runningCodeWindow ?? _activeCodeWindow ?? _primaryCodeWindow;
        TMP_InputField activeInput = document?.input ?? codeInput;
        Image activeHighlight = document?.errorHighlight ?? _errorHighlight;
        if (activeInput == null) return;

        // FIX BUG #2: TMP_InputField chỉ HIỆN con trỏ và TỰ CUỘN vào tầm
        // nhìn khi field đang được focus. Lúc lỗi xảy ra, focus đang ở nút
        // Run (vừa bấm xong) chứ không phải ở CodeInput, nên set caretPosition
        // suông trước đây KHÔNG có tác dụng nhìn thấy được. Phải chủ động
        // kích hoạt field trước.
        activeInput.ActivateInputField();
        activeInput.Select();

        int charIndex = GetCharIndexForLine(activeInput.text, lineNumber);
        if (charIndex >= 0)
        {
            // FIX BUG #3: ActivateInputField() mặc định CHỌN HẾT toàn bộ
            // text khi focus (giống hành vi "select all on focus" thường
            // thấy). Trước đây chỉ set caretPosition/stringPosition KHÔNG
            // đủ để hủy vùng chọn đó - điểm neo (anchor) cũ vẫn còn, khiến
            // cả đoạn code bị bôi xanh thay vì chỉ 1 dòng. Phải set CẢ
            // anchor VÀ focus về CÙNG 1 điểm để đảm bảo không còn selection.
            activeInput.selectionStringAnchorPosition = charIndex;
            activeInput.selectionStringFocusPosition = charIndex;
            activeInput.caretPosition = charIndex;
            activeInput.stringPosition = charIndex;
        }

        // Thanh màu là phần "cộng thêm" trực quan - bọc try/catch vì vị
        // trí chính xác phụ thuộc font-metric của TMP, có thể cần m tinh
        // chỉnh lại số +2f bên dưới nếu lệch nhẹ so với font của m.
        try
        {
            TMP_Text tmp = activeInput.textComponent;
            tmp.ForceMeshUpdate();

            int lineIndex = lineNumber - 1;   // TMP lineInfo 0-indexed
            if (activeHighlight == null || lineIndex < 0 || lineIndex >= tmp.textInfo.lineCount)
            {
                ClearErrorHighlight(document);
                return;
            }

            PositionLineHighlight(activeInput, activeHighlight, tmp.textInfo.lineInfo[lineIndex]);
        }
        catch
        {
            // Không tìm được vị trí chính xác -> bỏ qua thanh màu, con trỏ
            // vẫn đã nhảy đúng dòng ở trên nên vẫn hữu ích.
            ClearErrorHighlight(document);
        }
    }

    /// <summary>Shows the current primary-Drone statement without stealing
    /// editor focus; the learner can watch a loop advance line by line.</summary>
    private void HighlightExecutionLine(int lineNumber)
    {
        CodeWindowDocument document = _runningCodeWindow ?? _activeCodeWindow ?? _primaryCodeWindow;
        TMP_InputField activeInput = document?.input ?? codeInput;
        Image activeHighlight = document?.executionHighlight ?? _executionHighlight;
        if (activeInput == null || activeHighlight == null) return;

        try
        {
            TMP_Text tmp = activeInput.textComponent;
            tmp.ForceMeshUpdate();

            int lineIndex = lineNumber - 1;
            if (lineIndex < 0 || lineIndex >= tmp.textInfo.lineCount)
            {
                ClearExecutionHighlight(document);
                return;
            }

            PositionLineHighlight(activeInput, activeHighlight, tmp.textInfo.lineInfo[lineIndex]);
        }
        catch
        {
            ClearExecutionHighlight(document);
        }
    }

    private void ClearErrorHighlight(CodeWindowDocument document = null)
    {
        document ??= _runningCodeWindow ?? _activeCodeWindow;
        Image highlight = document?.errorHighlight ?? _errorHighlight;
        if (highlight != null) highlight.gameObject.SetActive(false);
    }

    private static void PositionLineHighlight(TMP_InputField input, Image highlight, TMP_LineInfo line)
    {
        TMP_Text tmp = input.textComponent;
        RectTransform highlightRect = highlight.rectTransform;
        RectTransform commonParent = highlightRect.parent as RectTransform;
        if (commonParent == null) return;

        // TMP line metrics are local to the text RectTransform. The highlight is
        // its sibling, so convert both bounds through world space instead of
        // mixing two unrelated anchored-position coordinate systems.
        Vector3 worldTop = tmp.rectTransform.TransformPoint(0f, line.ascender, 0f);
        Vector3 worldBottom = tmp.rectTransform.TransformPoint(0f, line.descender, 0f);
        float localTop = commonParent.InverseTransformPoint(worldTop).y;
        float localBottom = commonParent.InverseTransformPoint(worldBottom).y;

        highlightRect.localPosition = new Vector3(0f, localTop, highlightRect.localPosition.z);
        highlightRect.sizeDelta = new Vector2(0f, Mathf.Abs(localTop - localBottom) + 2f);
        highlight.gameObject.SetActive(true);
    }

    private void ClearExecutionHighlight(CodeWindowDocument document = null)
    {
        document ??= _runningCodeWindow ?? _activeCodeWindow;
        Image highlight = document?.executionHighlight ?? _executionHighlight;
        if (highlight != null) highlight.gameObject.SetActive(false);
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

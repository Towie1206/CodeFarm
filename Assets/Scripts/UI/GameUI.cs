// GameUI.cs
// FIX:
//   - Log: chỉ hiện N dòng cuối, không cần ScrollRect
//   - Inventory: 1 TMP_Text duy nhất, chỉ hiện item > 0, không tự phồng to
//   - Code input: multi-line + Tab = 4 spaces
//   - Bỏ ký tự Unicode (▶ ■) → ASCII thường
//   - Unsubscribe OnDestroy tránh duplicate event
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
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

    // ── Highlight dòng lỗi (tự tạo bằng code, không cần setup Inspector) ──
    private Image _errorHighlight;

    // ─────────────────────────────────────────────────────────
    private void Start()
    {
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
                codeInput.textComponent.enableWordWrapping = false;

            if (string.IsNullOrEmpty(codeInput.text))
                codeInput.text = DefaultCode();
        }

        BuildErrorHighlight();

        // FIX: tắt richText trên logText - print() của học sinh có thể
        // chứa ký tự '<' hoặc '>' (vd: print("x < 10")), nếu richText bật
        // TMP sẽ hiểu nhầm thành thẻ định dạng, làm mất chữ hoặc lỗi hiển thị.
        if (logText != null) logText.richText = false;

        if (runButton != null) runButton.onClick.AddListener(OnRun);
        if (stopButton != null) stopButton.onClick.AddListener(OnStop);

        // Script engine events
        if (scriptingEngine != null)
        {
            scriptingEngine.OnError += OnError;
            scriptingEngine.OnFinished += OnFinished;
            // FIX: print() trước đây chỉ vào Debug.Log (Unity Editor only,
            // không ai xem được trên bản WebGL build). Giờ hiện lên log
            // box trong game - công cụ debug cơ bản nhất của lập trình.
            scriptingEngine.OnPrint += OnScriptPrint;
        }

        // Inventory events
        if (inventory != null)
            inventory.OnItemChanged += (_, __) => RefreshInventory();

        Log("[Ready]");
        RefreshInventory();
    }

    private void OnDestroy()
    {
        // FIX: unsubscribe để tránh duplicate khi scene reload
        if (scriptingEngine != null)
        {
            scriptingEngine.OnError -= OnError;
            scriptingEngine.OnFinished -= OnFinished;
            scriptingEngine.OnPrint -= OnScriptPrint;
        }
        if (inventory != null)
            inventory.OnItemChanged -= (_, __) => RefreshInventory();
    }

    // ── Tab key ───────────────────────────────────────────────
    private void Update()
    {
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
            if (runButton != null) runButton.interactable = !running;
            if (stopButton != null) stopButton.interactable = running;
        }
    }

    // ── Buttons ───────────────────────────────────────────────
    private void OnRun()
    {
        if (scriptingEngine == null || codeInput == null) return;
        SoundManager.Instance.PlayClick();
        ClearErrorHighlight();   // xóa highlight lỗi cũ trước khi chạy lần mới
        Log("[RUN]");
        scriptingEngine.Run(codeInput.text);
    }

    private void OnStop()
    {
        SoundManager.Instance.PlayClick();
        scriptingEngine?.Stop();
        Log("[STOP]");
    }

    private void OnError(string msg)
    {
        SoundManager.Instance.PlayError();
        Log("ERR: " + msg);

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
        ClearErrorHighlight();   // chạy xong thành công -> xóa highlight lỗi cũ (nếu có)
        Log("[DONE]");
    }
    // FIX: hiện print() của học sinh trong log box - dùng tiền tố ">> "
    // để phân biệt với thông báo hệ thống ([RUN]/[DONE]/ERR:...)
    private void OnScriptPrint(string msg) => Log(">> " + msg);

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

        var sb = new System.Text.StringBuilder();
        foreach (ItemType item in System.Enum.GetValues(typeof(ItemType)))
        {
            float amt = inventory.Get(item);
            if (amt > 0)
                sb.AppendLine(item.ToString() + ": " + ((int)amt));
        }
        inventoryText.text = sb.Length > 0 ? sb.ToString().TrimEnd() : "(empty)";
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
        var textTransform = codeInput.textComponent.transform;
        var parent = textTransform.parent != null ? textTransform.parent : textTransform;

        var go = new GameObject("ErrorLineHighlight", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.SetSiblingIndex(textTransform.GetSiblingIndex());   // ngay trước text

        var img = go.AddComponent<Image>();
        img.color = new Color(0.85f, 0.20f, 0.20f, 0.30f);  // đỏ nhạt
        img.raycastTarget = false;   // không chặn click / gõ phím

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);

        _errorHighlight = img;
        _errorHighlight.gameObject.SetActive(false);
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
            var tmp = codeInput.textComponent;
            tmp.ForceMeshUpdate();

            int lineIndex = lineNumber - 1;   // TMP lineInfo 0-indexed
            if (_errorHighlight == null || lineIndex < 0 || lineIndex >= tmp.textInfo.lineCount)
            {
                ClearErrorHighlight();
                return;
            }

            var line = tmp.textInfo.lineInfo[lineIndex];
            float top = line.ascender;
            float bottom = line.descender;

            // Vì highlight giờ là SIBLING của text (không phải con), phải
            // tự cộng thêm vị trí HIỆN TẠI của text (do bị cuộn) để 2 bên
            // luôn khớp nhau trong không gian toạ độ của cha chung.
            float textY = tmp.rectTransform.anchoredPosition.y;

            var rt = _errorHighlight.rectTransform;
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

    private void ClearErrorHighlight()
    {
        if (_errorHighlight != null)
            _errorHighlight.gameObject.SetActive(false);
    }

    /// <summary>Trích số dòng từ message lỗi dạng "... at line N".</summary>
    private static int ExtractLineNumber(string errorMsg)
    {
        var match = Regex.Match(errorMsg, @"at line (\d+)");
        if (match.Success && int.TryParse(match.Groups[1].Value, out int line))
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
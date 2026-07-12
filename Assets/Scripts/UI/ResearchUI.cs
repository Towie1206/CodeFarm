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

public class ResearchUI : MonoBehaviour
{
    // ── References (kéo vào Inspector) ───────────────────────────
    [Header("Assign in Inspector")]
    public UnlockSystem unlocks;
    public InventorySystem inventory;

    // ── Catalog: danh sách unlock hiện trong panel ───────────────
    private static readonly (UnlockType t, string label, string desc)[] Catalog =
    {
        (UnlockType.Speed,      "Speed",       "Drone nhanh hơn 20%/lv (max lv5)" ),
        (UnlockType.Expand,     "Expand Map",  "Mở rộng farm thêm 1 ô"            ),
        (UnlockType.Trees,      "Trees",       "Tăng năng suất Wood từ Tree"       ),
        (UnlockType.Carrots,    "Carrots",     "Mở khóa Carrot + tăng năng suất"  ),
        (UnlockType.Sunflowers, "Sunflowers",  "Mở khóa Sunflower → Power"        ),
        (UnlockType.Pumpkins,   "Pumpkins",    "Mở khóa Pumpkin → Cactus chain"   ),
        (UnlockType.Cactus,     "Cactus",      "Mở khóa Cactus → Big yield"       ),
        (UnlockType.Loops,      "Loops",       "while / for trong script"          ),
        (UnlockType.Variables,  "Variables",   "Biến (x = ...) trong script"      ),
    };

    // ── Row runtime data ─────────────────────────────────────────
    private class Row
    {
        public UnlockType type;
        public TMP_Text lvlText;
        public TMP_Text costText;
        public Button btn;
        public Image btnImg;
    }
    private readonly List<Row> _rows = new List<Row>();

    // ── Panel state ──────────────────────────────────────────────
    private GameObject _panel;
    private bool _open;

    // Lưu delegate để unsubscribe đúng cách (không bị memory leak)
    private Action<ItemType, float> _invDelegate;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // Đặt RectTransform của object này thành full-canvas overlay
        var rt = gameObject.GetComponent<RectTransform>();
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
    }

    private void OnDestroy()
    {
        if (inventory != null && _invDelegate != null)
            inventory.OnItemChanged -= _invDelegate;
    }

    // ─────────────────────────────────────────────────────────────
    #region Build UI

    private void BuildUI()
    {
        // ── Toggle button (top-right) ─────────────────────────
        var togGO = UIRect("ResearchBtn", transform);
        SetRT(togGO,
            ancMin: new Vector2(1, 1), ancMax: new Vector2(1, 1),
            pivot: new Vector2(1, 1),
            pos: new Vector2(-10, -10),
            size: new Vector2(115, 34));

        var togImg = togGO.AddComponent<Image>();
        togImg.color = new Color(0.18f, 0.42f, 0.82f);

        var togBtn = togGO.AddComponent<Button>();
        togBtn.targetGraphic = togImg;
        var togColors = togBtn.colors;
        togColors.highlightedColor = new Color(0.28f, 0.55f, 0.95f);
        togColors.pressedColor = new Color(0.12f, 0.30f, 0.65f);
        togBtn.colors = togColors;
        togBtn.onClick.AddListener(Toggle);

        var togTxt = MakeTMP(togGO.transform, "Research", 14);
        Stretch(togTxt.gameObject);
        togTxt.alignment = TextAlignmentOptions.Center;
        togTxt.color = Color.white;

        // ── Main panel ────────────────────────────────────────
        _panel = UIRect("ResearchPanel", transform);
        SetRT(_panel,
            ancMin: new Vector2(1, 1), ancMax: new Vector2(1, 1),
            pivot: new Vector2(1, 1),
            pos: new Vector2(-460, -10),
            size: new Vector2(330, 0));   // height = auto via ContentSizeFitter

        _panel.AddComponent<Image>().color = new Color(0.07f, 0.08f, 0.12f, 0.97f);

        // ContentSizeFitter → panel tự co giãn chiều dọc theo số rows
        var csf = _panel.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var vg = _panel.AddComponent<VerticalLayoutGroup>();
        vg.padding = new RectOffset(8, 8, 8, 8);
        vg.spacing = 4;
        vg.childControlHeight = true;
        vg.childControlWidth = true;
        vg.childForceExpandHeight = false;
        vg.childForceExpandWidth = true;

        // Title
        var title = MakeTMP(_panel.transform, "— RESEARCH —", 15);
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(1f, 0.85f, 0.25f);
        LE(title.gameObject, height: 26);

        // Header
        BuildHeaderRow(_panel.transform);

        // Rows
        foreach (var (t, label, _) in Catalog)
            BuildRow(_panel.transform, t, label);

        // Ep Unity tinh lai layout ngay - tranh bug hien sai kich thuoc
        // o frame dau khi build nhieu LayoutGroup long nhau bang code.
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_panel.GetComponent<RectTransform>());

        _panel.SetActive(false);
    }

    private void BuildHeaderRow(Transform parent)
    {
        var hGO = UIRect("Header", parent);
        hGO.AddComponent<Image>().color = new Color(0.05f, 0.06f, 0.10f);
        LE(hGO,width: 730, height: 20);

        var hg = hGO.AddComponent<HorizontalLayoutGroup>();
        hg.padding = new RectOffset(6, 6, 2, 2);
        hg.spacing = 5;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        Color hc = new Color(0.55f, 0.55f, 0.65f);
        var h1 = MakeTMP(hGO.transform, "Name", 10); LE(h1.gameObject, width: 92); h1.color = hc;
        var h2 = MakeTMP(hGO.transform, "Lv", 10); LE(h2.gameObject, width: 28); h2.color = hc; h2.alignment = TextAlignmentOptions.Center;
        var h3 = MakeTMP(hGO.transform, "Cost", 10); h3.color = hc;
        h3.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        var h4 = MakeTMP(hGO.transform, "Buy", 10); LE(h4.gameObject, width: 58); h4.color = hc; h4.alignment = TextAlignmentOptions.Center;
    }

    private void BuildRow(Transform parent, UnlockType type, string label)
    {
        var rowGO = UIRect("Row_" + type, parent);
        rowGO.AddComponent<Image>().color = new Color(0.12f, 0.13f, 0.18f);
        LE(rowGO, height: 36);

        var hg = rowGO.AddComponent<HorizontalLayoutGroup>();
        hg.padding = new RectOffset(6, 6, 3, 3);
        hg.spacing = 5;
        hg.childControlHeight = true;
        hg.childControlWidth = false;
        hg.childForceExpandHeight = true;

        // Name
        var nameTxt = MakeTMP(rowGO.transform, label, 13);
        nameTxt.color = Color.white;
        LE(nameTxt.gameObject, width: 92);

        // Level
        var lvlTxt = MakeTMP(rowGO.transform, "Lv0", 12);
        lvlTxt.color = new Color(0.5f, 0.9f, 0.5f);
        lvlTxt.alignment = TextAlignmentOptions.Center;
        LE(lvlTxt.gameObject, width: 28);

        // Cost (flexible – chiếm phần còn lại)
        var costTxt = MakeTMP(rowGO.transform, "...", 11);
        costTxt.color = new Color(0.85f, 0.85f, 0.6f);
        costTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        // Unlock button
        var btnGO = UIRect("Btn", rowGO.transform);
        LE(btnGO, width: 58);

        var btnImg = btnGO.AddComponent<Image>();
        var btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = btnImg;

        var btnTxt = MakeTMP(btnGO.transform, "Unlock", 12);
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
        if (_open) RefreshRows();
    }

    private void RefreshRows()
    {
        if (unlocks == null || inventory == null) return;

        foreach (var r in _rows)
        {
            int lv = unlocks.NumUnlocked(r.type);
            var cost = unlocks.GetCost(r.type);
            bool max = (cost == null);
            bool can = !max && inventory.HasEnough(cost);

            r.lvlText.text = max ? "MAX" : $"Lv {lv}";
            r.costText.text = max ? "—" : CostStr(cost);

            r.btn.interactable = can && !max;

            // Màu button: xanh = đủ tiền, đỏ = thiếu, xám = maxed
            Color normal = max ? new Color(.35f, .35f, .35f)
                         : can ? new Color(.18f, .58f, .18f)
                               : new Color(.55f, .15f, .15f);

            var bc = r.btn.colors;
            bc.normalColor = normal;
            bc.highlightedColor = max ? normal : can
                                  ? new Color(.25f, .72f, .25f)
                                  : new Color(.65f, .22f, .22f);
            bc.disabledColor = new Color(.3f, .3f, .3f, .6f);
            r.btn.colors = bc;
        }
    }

    // ── Helpers ──────────────────────────────────────────────────
    private static string CostStr(List<ItemStack> costs)
    {
        if (costs == null || costs.Count == 0) return "Free";
        var sb = new System.Text.StringBuilder();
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
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void SetRT(GameObject go,
        Vector2 ancMin, Vector2 ancMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = ancMin;
        rt.anchorMax = ancMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void Stretch(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = rt.anchoredPosition = Vector2.zero;
    }

    private static TMP_Text MakeTMP(Transform parent, string text, int size)
    {
        var go = new GameObject("Txt", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        UITheme.Apply(tmp);   // dung font tuy chinh neu da gan trong UITheme
        return tmp;
    }

    private static void LE(GameObject go, float width = -1, float height = -1)
    {
        var le = go.AddComponent<LayoutElement>();
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
    }
}
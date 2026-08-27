using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scene-authored journey map for the CodeFarm curriculum. Static
/// presentation is baked into the LevelSelect scene; runtime code only applies
/// progression, hover/focus previews and scene-loading actions.
/// </summary>
public sealed class LevelSelectUI : MonoBehaviour
{
    private enum NodeState { Completed, Current, Locked }

    private static readonly Dictionary<string, Color> ConceptColors = new()
    {
        { "SEQUENCE",     new Color32(92, 179, 230, 255) },
        { "LOOP",         new Color32(95, 224, 107, 255) },
        { "FUNCTION",     new Color32(224, 168, 60, 255) },
        { "VARIABLE",     new Color32(171, 107, 224, 255) },
        { "POLYMORPHISM", new Color32(232, 104, 128, 255) },
        { "INHERITANCE",  new Color32(102, 151, 235, 255) },
        { "OOP DESIGN",   new Color32(230, 145, 66, 255) },
        { "NAVIGATION",   new Color32(66, 211, 190, 255) },
        { "PATHFINDING",  new Color32(247, 196, 82, 255) },
    };

    // These positions are presentation-only. Level ids and progression remain
    // the single linear curriculum defined in LevelData.
    private static readonly Vector2[] JourneyPositions =
    {
        new(-720f, -90f),
        new(-540f,  95f),
        new(-360f, -90f),
        new(-180f,  95f),
        new(   0f, -90f),
        new( 180f,  95f),
        new( 360f, -90f),
        new( 540f,  95f),
        new( 720f, -90f),
    };

    private const float HeaderHeight = 92f;
    private const float FooterHeight = 56f;
    private const float FrameWidth = 1700f;
    private const float DetailWidth = 1180f;
    private const float DetailHeight = 176f;
    // Keep the authored bounds tight to the 170px status label. At the 1.075x
    // preview scale this still leaves clearance between nodes spaced 180px apart.
    private const float NodeWidth = 170f;
    private const float NodeHeight = 190f;

    [Header("Authored Level Select UI (editable in Hierarchy)")]
    [SerializeField] private GameObject _authoredShell;
    [SerializeField] private TMP_Text _headerProgressText;
    [SerializeField] private Image _headerProgressFill;
    [SerializeField] private LevelSelectPathGraphic _routeGraphic;

    [Header("Shared hover / focus detail panel")]
    [SerializeField] private Image _detailAccent;
    [SerializeField] private TMP_Text _detailKicker;
    [SerializeField] private TMP_Text _detailTitle;
    [SerializeField] private TMP_Text _detailDescription;
    [SerializeField] private TMP_Text _detailObjective;
    [SerializeField] private TMP_Text _detailHint;
    [SerializeField] private TMP_Text _detailMeta;
    [SerializeField] private Image _detailStateBackground;
    [SerializeField] private TMP_Text _detailStateText;
    [SerializeField] private TMP_Text _detailLockReason;
    [SerializeField] private Button _detailActionButton;
    [SerializeField] private TMP_Text _detailActionText;

    [Header("Navigation")]
    [SerializeField] private Button _sandboxButton;
    [SerializeField] private TMP_Text _sandboxStatus;
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _resetButton;
    [SerializeField] private List<LevelSelectCardView> _cards = new();

    private int _highestLevel;
    private int _defaultPreviewLevelId;
    private LevelSelectCardView _activePreview;

    private void Start()
    {
        PrepareRoot();
        EnsureAuthoredHierarchy();
        BindAuthoredHierarchy();
        WireStaticButtons();
        RefreshProgression();
    }

    [ContextMenu("Authoring/Build Level Select Journey Hierarchy")]
    public void BuildAuthoredHierarchy()
    {
        if (Application.isPlaying) return;
        PrepareRoot();
        if (_authoredShell == null)
        {
            Transform existing = transform.Find("LevelSelectShell");
            if (existing != null) _authoredShell = existing.gameObject;
        }
        if (_authoredShell != null)
            DestroyImmediate(_authoredShell);
        ClearAuthoredReferences();
        EnsureAuthoredHierarchy();
        BindAuthoredHierarchy();
        WireStaticButtons();
        RefreshProgression();
    }

    public void HandleNodePreview(LevelSelectCardView view, bool focused)
    {
        if (view == null) return;
        if (focused)
        {
            ShowLevelDetails(view.levelId);
            return;
        }

        if (_activePreview == view)
            ShowLevelDetails(_defaultPreviewLevelId);
    }

    /// <summary>
    /// Public so automated UI verification and future controller/touch input
    /// can exercise exactly the same preview path as pointer hover.
    /// </summary>
    public void ShowLevelDetails(int levelId)
    {
        LevelDef level = LevelData.Get(levelId);
        if (level == null) return;

        LevelSelectCardView next = FindCard(levelId);
        if (_activePreview != null && _activePreview != next)
            _activePreview.SetPreviewed(false);
        _activePreview = next;
        if (_activePreview != null) _activePreview.SetPreviewed(true);

        NodeState state = GetState(level.id, _highestLevel);
        Color concept = GetConceptColor(level);
        Color stateColor = state switch
        {
            NodeState.Current => UITheme.DroneCyan,
            NodeState.Completed => UITheme.Success,
            _ => UITheme.TextSecondary
        };

        if (_detailAccent != null) _detailAccent.color = concept;
        if (_detailKicker != null)
        {
            _detailKicker.text = $"BÀI {level.id + 1:00}  /  {level.conceptTag}";
            _detailKicker.color = state == NodeState.Locked
                ? UITheme.TextSecondary : concept;
        }
        if (_detailTitle != null) _detailTitle.text = level.title;
        if (_detailDescription != null) _detailDescription.text = level.subtitle;
        if (_detailObjective != null) _detailObjective.text = BuildObjectiveSummary(level);
        if (_detailHint != null) _detailHint.text = "GỢI Ý  /  " + level.hint;
        if (_detailMeta != null)
        {
            string pace = level.timeLimit > 0f
                ? $"GIỚI HẠN {level.timeLimit:0} GIÂY"
                : "KHÔNG GIỚI HẠN";
            _detailMeta.text = $"FARM {level.worldSize}×{level.worldSize}   •   {pace}";
        }
        if (_detailStateText != null)
        {
            _detailStateText.text = state switch
            {
                NodeState.Current => "SẴN SÀNG",
                NodeState.Completed => "HOÀN THÀNH",
                _ => "BỊ KHÓA"
            };
            _detailStateText.color = stateColor;
        }
        if (_detailStateBackground != null)
            _detailStateBackground.color = UITheme.WithAlpha(stateColor, 0.13f);
        if (_detailLockReason != null)
        {
            _detailLockReason.text = state switch
            {
                NodeState.Locked => $"Hoàn thành Bài {level.id:00} để mở node này.",
                NodeState.Completed => "Bạn có thể chơi lại bài này bất cứ lúc nào.",
                _ => "Đây là nhiệm vụ tiếp theo trong lộ trình."
            };
            _detailLockReason.color = state == NodeState.Locked
                ? UITheme.TextSecondary : UITheme.TextPrimary;
        }

        ConfigureDetailAction(level, state);
    }

    private void ClearAuthoredReferences()
    {
        _authoredShell = null;
        _headerProgressText = null;
        _headerProgressFill = null;
        _routeGraphic = null;
        _detailAccent = null;
        _detailKicker = null;
        _detailTitle = null;
        _detailDescription = null;
        _detailObjective = null;
        _detailHint = null;
        _detailMeta = null;
        _detailStateBackground = null;
        _detailStateText = null;
        _detailLockReason = null;
        _detailActionButton = null;
        _detailActionText = null;
        _sandboxButton = null;
        _sandboxStatus = null;
        _backButton = null;
        _resetButton = null;
        _activePreview = null;
        _cards ??= new List<LevelSelectCardView>();
        _cards.Clear();
    }

    private void PrepareRoot()
    {
        RectTransform root = GetComponent<RectTransform>();
        if (root == null) return;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        root.localScale = Vector3.one;

        Image background = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
        background.color = UITheme.Canvas;
        background.raycastTarget = true;
    }

    private void EnsureAuthoredHierarchy()
    {
        if (_authoredShell == null)
        {
            Transform existing = transform.Find("LevelSelectShell");
            if (existing != null) _authoredShell = existing.gameObject;
        }

        if (_authoredShell != null &&
            _authoredShell.transform.Find("MainFrame/JourneyStage/RouteViewport") != null)
            return;

        // Upgrade safety for a scene that has not been re-baked yet.
        if (_authoredShell != null)
        {
            GameObject stale = _authoredShell;
            ClearAuthoredReferences();
            if (Application.isPlaying)
            {
                stale.SetActive(false);
                Destroy(stale);
            }
            else
            {
                DestroyImmediate(stale);
            }
        }

        _authoredShell = UIRect("LevelSelectShell", transform);
        Stretch(_authoredShell.GetComponent<RectTransform>());
        BuildBackdrop(_authoredShell.transform);
        BuildHeader(_authoredShell.transform);
        BuildMainFrame(_authoredShell.transform);
        BuildFooter(_authoredShell.transform);
    }

    private void BuildBackdrop(Transform parent)
    {
        GameObject backdrop = UIRect("JourneyBackdrop", parent,
            typeof(LevelSelectBackdropGraphic));
        Stretch(backdrop.GetComponent<RectTransform>());
        LevelSelectBackdropGraphic graphic = backdrop.GetComponent<LevelSelectBackdropGraphic>();
        graphic.raycastTarget = false;
        graphic.Configure(
            Color.Lerp(UITheme.Canvas, new Color32(24, 48, 68, 255), 0.48f),
            Color.Lerp(UITheme.Canvas, UITheme.Editor, 0.68f),
            UITheme.WithAlpha(UITheme.Success, 0.10f),
            UITheme.WithAlpha(UITheme.DroneCyan, 0.045f));

        CreateAmbientGlow("CyanAtmosphere", parent, new Vector2(610f, 180f),
            720f, UITheme.WithAlpha(UITheme.DroneCyan, 0.025f));
        CreateAmbientGlow("AmberAtmosphere", parent, new Vector2(-690f, -180f),
            560f, UITheme.WithAlpha(UITheme.MysteryAmber, 0.022f));
    }

    private static void CreateAmbientGlow(string name, Transform parent, Vector2 position,
        float size, Color color)
    {
        GameObject glow = UIRect(name, parent, typeof(LevelSelectCircleGraphic));
        SetRect(glow.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position,
            new Vector2(size, size));
        LevelSelectCircleGraphic circle = glow.GetComponent<LevelSelectCircleGraphic>();
        circle.Configure(color, Color.clear, 0f);
        circle.raycastTarget = false;
    }

    private void BuildHeader(Transform parent)
    {
        GameObject header = UIRect("AppHeader", parent, typeof(Image), typeof(Outline));
        SetRect(header.GetComponent<RectTransform>(),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, HeaderHeight));
        header.GetComponent<Image>().color = UITheme.WithAlpha(UITheme.Panel, 0.91f);
        Outline outline = header.GetComponent<Outline>();
        outline.effectColor = UITheme.Border;
        outline.effectDistance = new Vector2(0f, -1f);

        GameObject inner = UIRect("HeaderContent", header.transform);
        RectTransform innerRect = inner.GetComponent<RectTransform>();
        innerRect.anchorMin = new Vector2(0.5f, 0f);
        innerRect.anchorMax = new Vector2(0.5f, 1f);
        innerRect.pivot = new Vector2(0.5f, 0.5f);
        innerRect.anchoredPosition = Vector2.zero;
        innerRect.sizeDelta = new Vector2(FrameWidth, 0f);

        _backButton = CreateButton("BackButton", inner.transform, "BACK", UITheme.Surface);
        SetRect(_backButton.GetComponent<RectTransform>(),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(82f, 48f));

        TMP_Text eyebrow = CreateText("ProductLabel", inner.transform,
            "CODEFARM  /  CURRICULUM MAP", UITypeStyle.Caption);
        SetRect(eyebrow.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(104f, -17f), new Vector2(520f, 18f));
        eyebrow.color = UITheme.DroneCyan;
        eyebrow.fontStyle = FontStyles.Bold;

        TMP_Text title = CreateText("ScreenTitle", inner.transform,
            "LỘ TRÌNH CODEFARM", UITypeStyle.Display);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(104f, -39f), new Vector2(620f, 40f));
        title.color = UITheme.TextPrimary;

        GameObject progressCard = UIRect("HeaderProgress", inner.transform, typeof(Image));
        SetRect(progressCard.GetComponent<RectTransform>(),
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-232f, 0f), new Vector2(252f, 52f));
        progressCard.GetComponent<Image>().color = UITheme.WithAlpha(UITheme.Surface, 0.88f);

        _headerProgressText = CreateText("ProgressLabel", progressCard.transform,
            $"TIẾN TRÌNH  /  0 OF {LevelData.All.Count}", UITypeStyle.Caption);
        SetTopRect(_headerProgressText.rectTransform, 14f, 8f, 224f, 18f);
        _headerProgressText.color = UITheme.TextPrimary;
        _headerProgressText.fontStyle = FontStyles.Bold;

        GameObject track = UIRect("ProgressTrack", progressCard.transform, typeof(Image));
        SetTopRect(track.GetComponent<RectTransform>(), 14f, 34f, 224f, 6f);
        track.GetComponent<Image>().color = UITheme.Border;
        GameObject fill = UIRect("ProgressFill", track.transform, typeof(Image));
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
        _headerProgressFill = fill.GetComponent<Image>();
        _headerProgressFill.color = UITheme.Success;

        _sandboxButton = CreateButton("SandboxButton", inner.transform,
            "SANDBOX  /  LOCKED", UITheme.Surface);
        SetRect(_sandboxButton.GetComponent<RectTransform>(),
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            Vector2.zero, new Vector2(210f, 52f));
        _sandboxStatus = _sandboxButton.GetComponentInChildren<TMP_Text>(true);
    }

    private void BuildMainFrame(Transform parent)
    {
        GameObject main = UIRect("MainFrame", parent);
        RectTransform mainRect = main.GetComponent<RectTransform>();
        mainRect.anchorMin = new Vector2(0.5f, 0f);
        mainRect.anchorMax = new Vector2(0.5f, 1f);
        mainRect.pivot = new Vector2(0.5f, 0.5f);
        mainRect.anchoredPosition = new Vector2(0f, (FooterHeight - HeaderHeight) * 0.5f);
        mainRect.sizeDelta = new Vector2(FrameWidth, -(HeaderHeight + FooterHeight + 20f));

        BuildJourneyStage(main.transform);
    }

    private void BuildJourneyStage(Transform parent)
    {
        GameObject stage = UIRect("JourneyStage", parent, typeof(Image), typeof(Outline));
        Stretch(stage.GetComponent<RectTransform>());
        stage.GetComponent<Image>().color = UITheme.WithAlpha(UITheme.Panel, 0.48f);
        Outline outline = stage.GetComponent<Outline>();
        outline.effectColor = UITheme.WithAlpha(UITheme.Border, 0.72f);
        outline.effectDistance = new Vector2(1f, -1f);

        TMP_Text heading = CreateText("JourneyHeading", stage.transform,
            $"MISSION TRAIL  /  {LevelData.All.Count} NODES", UITypeStyle.Heading);
        SetTopRect(heading.rectTransform, 22f, 18f, 520f, 28f);
        heading.color = UITheme.TextPrimary;

        TMP_Text hint = CreateText("JourneyHint", stage.transform,
            "Rê chuột hoặc dùng phím điều hướng để xem chi tiết. Click node để vào bài.",
            UITypeStyle.Caption);
        SetTopRect(hint.rectTransform, 22f, 48f, 760f, 18f);
        hint.color = UITheme.TextSecondary;

        GameObject routeViewport = UIRect("RouteViewport", stage.transform);
        RectTransform routeRect = routeViewport.GetComponent<RectTransform>();
        routeRect.anchorMin = Vector2.zero;
        routeRect.anchorMax = Vector2.one;
        routeRect.offsetMin = new Vector2(18f, DetailHeight + 34f);
        routeRect.offsetMax = new Vector2(-18f, -72f);

        GameObject path = UIRect("JourneyPath", routeViewport.transform,
            typeof(LevelSelectPathGraphic));
        Stretch(path.GetComponent<RectTransform>());
        _routeGraphic = path.GetComponent<LevelSelectPathGraphic>();
        _routeGraphic.raycastTarget = false;
        _routeGraphic.Configure(JourneyPositions,
            UITheme.WithAlpha(UITheme.Border, 0.88f),
            UITheme.WithAlpha(UITheme.DroneCyan, 0.95f),
            UITheme.WithAlpha(UITheme.Success, 0.95f));

        _cards.Clear();
        for (int i = 0; i < LevelData.All.Count; i++)
        {
            Vector2 position = i < JourneyPositions.Length
                ? JourneyPositions[i]
                : new Vector2((i - 3) * 220f, 0f);
            _cards.Add(BuildNode(routeViewport.transform, LevelData.All[i], position));
        }

        BuildDetailPanel(stage.transform);
    }

    private LevelSelectCardView BuildNode(Transform parent, LevelDef level, Vector2 position)
    {
        GameObject node = UIRect($"MissionNode_{level.id + 1:00}", parent,
            typeof(LevelSelectCardView));
        RectTransform nodeRect = node.GetComponent<RectTransform>();
        SetRect(nodeRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), position, new Vector2(NodeWidth, NodeHeight));

        LevelSelectCardView view = node.GetComponent<LevelSelectCardView>();
        view.levelId = level.id;
        view.nodeTransform = nodeRect;

        GameObject halo = UIRect("NodeHalo", node.transform, typeof(LevelSelectCircleGraphic));
        SetRect(halo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 17f),
            new Vector2(152f, 152f));
        view.haloGraphic = halo.GetComponent<LevelSelectCircleGraphic>();
        view.haloGraphic.raycastTarget = false;

        GameObject buttonObject = UIRect("NodeButton", node.transform,
            typeof(LevelSelectCircleGraphic), typeof(Button));
        SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 17f),
            new Vector2(118f, 118f));
        view.nodeGraphic = buttonObject.GetComponent<LevelSelectCircleGraphic>();
        view.nodeButton = buttonObject.GetComponent<Button>();
        view.nodeButton.targetGraphic = view.nodeGraphic;
        view.nodeButton.transition = Selectable.Transition.None;

        view.conceptText = CreateText("ConceptTag", buttonObject.transform,
            level.conceptTag, UITypeStyle.Caption);
        SetRect(view.conceptText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(102f, 18f));
        view.conceptText.alignment = TextAlignmentOptions.Center;
        view.conceptText.fontStyle = FontStyles.Bold;
        view.conceptText.fontSize = Mathf.Min(view.conceptText.fontSize, 9.5f);

        view.numberText = CreateText("MissionNumber", buttonObject.transform,
            $"{level.id + 1:00}", UITypeStyle.Display);
        SetRect(view.numberText.rectTransform, new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f),
            new Vector2(92f, 46f));
        view.numberText.alignment = TextAlignmentOptions.Center;
        view.numberText.fontSize = 31f;

        view.statusText = CreateText("NodeStatus", node.transform,
            "BỊ KHÓA", UITypeStyle.Caption);
        SetRect(view.statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(170f, 22f));
        view.statusText.alignment = TextAlignmentOptions.Center;
        view.statusText.fontStyle = FontStyles.Bold;

        view.lockIcon = BuildLockIcon(node.transform);
        view.checkIcon = BuildCheckBadge(node.transform, "CompleteBadge", UITheme.Success);
        view.currentMarker = BuildCurrentBadge(node.transform);
        return view;
    }

    private static GameObject BuildLockIcon(Transform parent)
    {
        GameObject root = UIRect("LockIcon", parent);
        SetRect(root.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 15f),
            new Vector2(48f, 54f));

        GameObject shackle = UIRect("Shackle", root.transform, typeof(LevelSelectCircleGraphic));
        SetRect(shackle.GetComponent<RectTransform>(), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f),
            new Vector2(30f, 30f));
        LevelSelectCircleGraphic shackleGraphic = shackle.GetComponent<LevelSelectCircleGraphic>();
        shackleGraphic.Configure(Color.clear, UITheme.TextSecondary, 0.28f);
        shackleGraphic.raycastTarget = false;

        GameObject body = UIRect("LockBody", root.transform, typeof(Image));
        SetRect(body.GetComponent<RectTransform>(), new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero,
            new Vector2(40f, 30f));
        body.GetComponent<Image>().color = UITheme.TextSecondary;
        body.GetComponent<Image>().raycastTarget = false;

        GameObject keyhole = UIRect("Keyhole", body.transform, typeof(LevelSelectCircleGraphic));
        SetRect(keyhole.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f),
            new Vector2(8f, 8f));
        LevelSelectCircleGraphic keyholeGraphic = keyhole.GetComponent<LevelSelectCircleGraphic>();
        keyholeGraphic.Configure(UITheme.Editor, Color.clear, 0f);
        keyholeGraphic.raycastTarget = false;
        return root;
    }

    private static GameObject BuildCheckBadge(Transform parent, string name, Color color)
    {
        GameObject badge = UIRect(name, parent, typeof(LevelSelectCircleGraphic));
        SetRect(badge.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(47f, 64f),
            new Vector2(34f, 34f));
        LevelSelectCircleGraphic circle = badge.GetComponent<LevelSelectCircleGraphic>();
        circle.Configure(color, UITheme.TextPrimary, 0.10f);
        circle.raycastTarget = false;

        GameObject shortStroke = UIRect("CheckShort", badge.transform, typeof(Image));
        SetRect(shortStroke.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-5f, -1f),
            new Vector2(5f, 14f));
        shortStroke.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, 43f);
        shortStroke.GetComponent<Image>().color = UITheme.Editor;
        shortStroke.GetComponent<Image>().raycastTarget = false;

        GameObject longStroke = UIRect("CheckLong", badge.transform, typeof(Image));
        SetRect(longStroke.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(4f, 1f),
            new Vector2(5f, 21f));
        longStroke.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, -42f);
        longStroke.GetComponent<Image>().color = UITheme.Editor;
        longStroke.GetComponent<Image>().raycastTarget = false;
        return badge;
    }

    private static GameObject BuildCurrentBadge(Transform parent)
    {
        GameObject badge = UIRect("CurrentBadge", parent, typeof(LevelSelectCircleGraphic));
        SetRect(badge.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(47f, 64f),
            new Vector2(34f, 34f));
        LevelSelectCircleGraphic circle = badge.GetComponent<LevelSelectCircleGraphic>();
        circle.Configure(UITheme.DroneCyan, UITheme.TextPrimary, 0.10f);
        circle.raycastTarget = false;

        GameObject core = UIRect("ReadyCore", badge.transform, typeof(LevelSelectCircleGraphic));
        SetRect(core.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(10f, 10f));
        LevelSelectCircleGraphic coreGraphic = core.GetComponent<LevelSelectCircleGraphic>();
        coreGraphic.Configure(UITheme.Editor, Color.clear, 0f);
        coreGraphic.raycastTarget = false;
        return badge;
    }

    private void BuildDetailPanel(Transform parent)
    {
        GameObject panel = UIRect("LevelDetailPanel", parent, typeof(Image), typeof(Outline));
        SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f),
            new Vector2(DetailWidth, DetailHeight));
        panel.GetComponent<Image>().color = UITheme.WithAlpha(UITheme.Surface, 0.97f);
        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = UITheme.Border;
        outline.effectDistance = new Vector2(1f, -1f);

        GameObject accent = UIRect("ConceptAccent", panel.transform, typeof(Image));
        RectTransform accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(6f, 0f);
        _detailAccent = accent.GetComponent<Image>();
        _detailAccent.raycastTarget = false;

        _detailKicker = CreateText("DetailKicker", panel.transform,
            "BÀI 01  /  SEQUENCE", UITypeStyle.Caption);
        SetTopRect(_detailKicker.rectTransform, 24f, 14f, 540f, 18f);
        _detailKicker.fontStyle = FontStyles.Bold;

        _detailTitle = CreateText("DetailTitle", panel.transform,
            "Hướng Dẫn", UITypeStyle.Display);
        SetTopRect(_detailTitle.rectTransform, 24f, 34f, 660f, 36f);
        _detailTitle.fontSize = 25f;

        _detailDescription = CreateText("DetailDescription", panel.transform,
            "Học cách điều khiển Drone", UITypeStyle.Body);
        SetTopRect(_detailDescription.rectTransform, 24f, 72f, 680f, 23f);
        _detailDescription.color = UITheme.TextSecondary;

        GameObject objective = UIRect("ObjectiveSummary", panel.transform, typeof(Image));
        SetTopRect(objective.GetComponent<RectTransform>(), 24f, 103f, 688f, 52f);
        objective.GetComponent<Image>().color = UITheme.Editor;
        _detailObjective = CreateText("ObjectiveText", objective.transform,
            "MỤC TIÊU  /  Chạy script lần đầu", UITypeStyle.Caption);
        Stretch(_detailObjective.rectTransform, new Vector2(12f, 5f), new Vector2(-12f, -5f));
        _detailObjective.textWrappingMode = TextWrappingModes.Normal;
        _detailObjective.overflowMode = TextOverflowModes.Ellipsis;
        _detailObjective.color = UITheme.TextPrimary;

        GameObject divider = UIRect("DetailDivider", panel.transform, typeof(Image));
        SetRect(divider.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(0f, 0.5f), new Vector2(742f, 0f), new Vector2(1f, -28f));
        divider.GetComponent<Image>().color = UITheme.Border;
        divider.GetComponent<Image>().raycastTarget = false;

        GameObject state = UIRect("DetailState", panel.transform, typeof(Image));
        SetTopRect(state.GetComponent<RectTransform>(), 770f, 14f, 164f, 25f);
        _detailStateBackground = state.GetComponent<Image>();
        _detailStateText = CreateText("StateText", state.transform, "SẴN SÀNG", UITypeStyle.Caption);
        Stretch(_detailStateText.rectTransform);
        _detailStateText.alignment = TextAlignmentOptions.Center;
        _detailStateText.fontStyle = FontStyles.Bold;

        _detailMeta = CreateText("DetailMeta", panel.transform,
            "FARM 3×3   •   KHÔNG GIỚI HẠN", UITypeStyle.Caption);
        SetTopRect(_detailMeta.rectTransform, 770f, 49f, 380f, 20f);
        _detailMeta.color = UITheme.MysteryAmber;
        _detailMeta.fontStyle = FontStyles.Bold;

        _detailLockReason = CreateText("DetailAccessText", panel.transform,
            "Đây là nhiệm vụ tiếp theo trong lộ trình.", UITypeStyle.Caption);
        SetTopRect(_detailLockReason.rectTransform, 770f, 75f, 380f, 21f);
        _detailLockReason.color = UITheme.TextPrimary;

        _detailHint = CreateText("DetailHint", panel.transform,
            "GỢI Ý  /  Bấm Run để bắt đầu.", UITypeStyle.Caption);
        SetTopRect(_detailHint.rectTransform, 770f, 100f, 380f, 30f);
        _detailHint.textWrappingMode = TextWrappingModes.Normal;
        _detailHint.overflowMode = TextOverflowModes.Ellipsis;
        _detailHint.color = UITheme.TextSecondary;

        _detailActionButton = CreateButton("DetailAction", panel.transform,
            "START MISSION", UITheme.DroneCyan);
        SetRect(_detailActionButton.GetComponent<RectTransform>(), new Vector2(1f, 0f),
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 14f),
            new Vector2(232f, 40f));
        _detailActionText = _detailActionButton.GetComponentInChildren<TMP_Text>(true);
    }

    private void BuildFooter(Transform parent)
    {
        GameObject footer = UIRect("AppFooter", parent, typeof(Image), typeof(Outline));
        SetRect(footer.GetComponent<RectTransform>(),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            Vector2.zero, new Vector2(0f, FooterHeight));
        footer.GetComponent<Image>().color = UITheme.WithAlpha(UITheme.Panel, 0.88f);
        Outline outline = footer.GetComponent<Outline>();
        outline.effectColor = UITheme.Border;
        outline.effectDistance = new Vector2(0f, 1f);

        GameObject inner = UIRect("FooterContent", footer.transform);
        RectTransform innerRect = inner.GetComponent<RectTransform>();
        innerRect.anchorMin = new Vector2(0.5f, 0f);
        innerRect.anchorMax = new Vector2(0.5f, 1f);
        innerRect.pivot = new Vector2(0.5f, 0.5f);
        innerRect.sizeDelta = new Vector2(FrameWidth, 0f);

        TMP_Text legend = CreateText("StateLegend", inner.transform,
            "● CURRENT    ● COMPLETE    ● LOCKED", UITypeStyle.Caption);
        SetRect(legend.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), Vector2.zero, new Vector2(460f, 22f));
        legend.color = UITheme.TextSecondary;

        TMP_Text hint = CreateText("FooterHint", inner.transform,
            "Hover để xem chi tiết  •  Click node đã mở để bắt đầu", UITypeStyle.Caption);
        SetRect(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 22f));
        hint.alignment = TextAlignmentOptions.Center;
        hint.color = UITheme.TextSecondary;

        _resetButton = CreateButton("ResetButton", inner.transform,
            "RESET PROGRESS", UITheme.WithAlpha(UITheme.Danger, 0.66f));
        SetRect(_resetButton.GetComponent<RectTransform>(),
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            Vector2.zero, new Vector2(164f, 36f));
    }

    private void BindAuthoredHierarchy()
    {
        if (_authoredShell == null) return;
        _cards ??= new List<LevelSelectCardView>();
        _cards.RemoveAll(card => card == null);
        if (_cards.Count != LevelData.All.Count)
        {
            _cards.Clear();
            _cards.AddRange(_authoredShell.GetComponentsInChildren<LevelSelectCardView>(true));
            _cards.Sort((a, b) => a.levelId.CompareTo(b.levelId));
        }

        foreach (LevelSelectCardView card in _cards)
            card.Bind(this);
        WireNodeNavigation();
    }

    private void WireStaticButtons()
    {
        if (_backButton != null)
        {
            _backButton.onClick.RemoveAllListeners();
            _backButton.onClick.AddListener(() => SceneLoader.Load("MainMenu"));
        }
        if (_resetButton != null)
        {
            _resetButton.onClick.RemoveAllListeners();
            _resetButton.onClick.AddListener(OnReset);
        }
    }

    private void WireNodeNavigation()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            Button button = _cards[i].nodeButton;
            if (button == null) continue;
            Navigation navigation = new() { mode = Navigation.Mode.Explicit };
            navigation.selectOnLeft = i > 0 ? _cards[i - 1].nodeButton : _backButton;
            navigation.selectOnRight = i < _cards.Count - 1
                ? _cards[i + 1].nodeButton : _sandboxButton;
            navigation.selectOnUp = i < _cards.Count - 1
                ? _cards[i + 1].nodeButton : _sandboxButton;
            navigation.selectOnDown = i > 0 ? _cards[i - 1].nodeButton : _resetButton;
            button.navigation = navigation;
        }
    }

    private void RefreshProgression()
    {
        int count = LevelData.All.Count;
        _highestLevel = Mathf.Clamp(PlayerPrefs.GetInt("HighestLevel", 0), 0, count);
        float progress = count > 0 ? _highestLevel / (float)count : 0f;

        if (_headerProgressText != null)
            _headerProgressText.text = $"TIẾN TRÌNH  /  {_highestLevel} OF {count}";
        SetFill(_headerProgressFill, progress);
        if (_routeGraphic != null) _routeGraphic.SetProgress(_highestLevel);

        foreach (LevelSelectCardView card in _cards)
        {
            LevelDef level = LevelData.Get(card.levelId);
            if (level == null) continue;
            ApplyNodeState(card, level, GetState(level.id, _highestLevel));
        }

        _defaultPreviewLevelId = count == 0 ? 0
            : Mathf.Clamp(_highestLevel, 0, count - 1);
        ShowLevelDetails(_defaultPreviewLevelId);
        RefreshSandbox(_highestLevel);
    }

    private void ApplyNodeState(LevelSelectCardView view, LevelDef level, NodeState state)
    {
        Color concept = GetConceptColor(level);
        Color fill = state switch
        {
            NodeState.Current => Color.Lerp(UITheme.Surface, UITheme.DroneCyan, 0.13f),
            NodeState.Completed => Color.Lerp(UITheme.Surface, UITheme.Success, 0.05f),
            _ => UITheme.WithAlpha(UITheme.Panel, 0.96f)
        };
        Color ring = state switch
        {
            NodeState.Current => UITheme.DroneCyan,
            NodeState.Completed => UITheme.Success,
            _ => UITheme.Border
        };
        Color text = state == NodeState.Locked
            ? UITheme.WithAlpha(UITheme.TextSecondary, 0.58f)
            : UITheme.TextPrimary;

        view.nodeGraphic.Configure(fill, ring, state == NodeState.Current ? 0.15f : 0.12f);
        view.haloGraphic.Configure(Color.clear,
            UITheme.WithAlpha(state == NodeState.Current ? concept : ring,
                state == NodeState.Current ? 0.48f : state == NodeState.Completed ? 0.18f : 0.08f),
            state == NodeState.Current ? 0.055f : 0.032f);
        view.numberText.color = text;
        view.conceptText.color = state == NodeState.Locked
            ? UITheme.WithAlpha(UITheme.TextSecondary, 0.58f) : concept;
        view.statusText.text = state switch
        {
            NodeState.Current => "SẴN SÀNG",
            NodeState.Completed => "HOÀN THÀNH",
            _ => "BỊ KHÓA"
        };
        view.statusText.color = state switch
        {
            NodeState.Current => UITheme.DroneCyan,
            NodeState.Completed => UITheme.Success,
            _ => UITheme.TextSecondary
        };

        bool unlocked = state != NodeState.Locked;
        view.isUnlocked = unlocked;
        view.isCurrent = state == NodeState.Current;
        view.isCompleted = state == NodeState.Completed;
        view.lockIcon.SetActive(state == NodeState.Locked);
        view.checkIcon.SetActive(state == NodeState.Completed);
        view.currentMarker.SetActive(state == NodeState.Current);
        view.nodeButton.interactable = unlocked;
        view.nodeButton.onClick.RemoveAllListeners();
        if (unlocked)
        {
            int id = level.id;
            string scene = level.sceneName;
            view.nodeButton.onClick.AddListener(() => LoadLevel(id, scene));
        }
    }

    private void ConfigureDetailAction(LevelDef level, NodeState state)
    {
        if (_detailActionButton == null) return;
        bool unlocked = state != NodeState.Locked;
        _detailActionButton.interactable = unlocked;
        _detailActionButton.onClick.RemoveAllListeners();
        if (unlocked)
        {
            int id = level.id;
            string scene = level.sceneName;
            _detailActionButton.onClick.AddListener(() => LoadLevel(id, scene));
        }

        if (_detailActionText != null)
            _detailActionText.text = state switch
            {
                NodeState.Current => "START MISSION",
                NodeState.Completed => "REPLAY MISSION",
                _ => "LOCKED"
            };
        UITheme.StyleButton(_detailActionButton,
            state == NodeState.Current ? UITheme.DroneCyan
                : state == NodeState.Completed ? UITheme.Panel : UITheme.Border,
            state == NodeState.Current ? UITheme.Editor
                : state == NodeState.Completed ? UITheme.TextPrimary : UITheme.TextSecondary);
    }

    private void RefreshSandbox(int highest)
    {
        bool unlocked = LevelData.IsCurriculumComplete(highest);
#if UNITY_EDITOR
        unlocked = true;
#endif
        if (_sandboxStatus != null)
        {
            _sandboxStatus.text = unlocked ? "SANDBOX  /  OPEN" : "SANDBOX  /  LOCKED";
            _sandboxStatus.color = unlocked ? UITheme.MysteryAmber : UITheme.TextSecondary;
        }
        if (_sandboxButton == null) return;
        _sandboxButton.interactable = unlocked;
        _sandboxButton.onClick.RemoveAllListeners();
        if (unlocked) _sandboxButton.onClick.AddListener(() => SceneLoader.Load("Sandbox"));
        UITheme.StyleButton(_sandboxButton,
            unlocked ? UITheme.WithAlpha(UITheme.MysteryAmber, 0.20f) : UITheme.Surface,
            unlocked ? UITheme.MysteryAmber : UITheme.TextSecondary);
        // StyleButton reapplies the child label; restore the state copy.
        if (_sandboxStatus != null)
            _sandboxStatus.text = unlocked ? "SANDBOX  /  OPEN" : "SANDBOX  /  LOCKED";
    }

    private void LoadLevel(int id, string scene)
    {
        LevelManager.SelectedLevelId = id;
        SceneLoader.Load(scene);
    }

    private void OnReset()
    {
        ConfirmDialog.Show(
            transform,
            "Xóa toàn bộ tiến trình?",
            "Thao tác này sẽ xóa toàn bộ tiến trình học tập, tài nguyên, trạng thái farm " +
            "và các mốc Research. Không thể hoàn tác.",
            onConfirm: () =>
            {
                PlayerPrefs.DeleteKey("HighestLevel");
                PlayerPrefs.DeleteKey("CF_TutorialDone");
                PlayerPrefs.DeleteKey("CF_HasPlayed");
                PlayerPrefs.DeleteKey("CodeFarm_Save_v1");
                PlayerPrefs.Save();
                SceneLoader.Load("LevelSelect");
            });
    }

    private LevelSelectCardView FindCard(int levelId)
        => _cards.Find(card => card != null && card.levelId == levelId);

    private static NodeState GetState(int levelId, int highest)
    {
        if (highest >= LevelData.All.Count || levelId < highest)
            return NodeState.Completed;
        return levelId == highest ? NodeState.Current : NodeState.Locked;
    }

    private static Color GetConceptColor(LevelDef level)
        => ConceptColors.TryGetValue(level.conceptTag, out Color found)
            ? found : UITheme.DroneCyan;

    private static string BuildObjectiveSummary(LevelDef level)
    {
        if (level.objectives == null || level.objectives.Count == 0)
            return "MỤC TIÊU  /  Hoàn thành quy trình của bài học";

        StringBuilder builder = new("MỤC TIÊU  /  ");
        int visible = Mathf.Min(2, level.objectives.Count);
        for (int i = 0; i < visible; i++)
        {
            if (i > 0) builder.Append("   •   ");
            builder.Append(level.objectives[i].description);
        }
        if (level.objectives.Count > visible)
            builder.Append($"   +{level.objectives.Count - visible} mục tiêu");
        return builder.ToString();
    }

    private static void SetFill(Image image, float amount)
    {
        if (image == null) return;
        RectTransform rect = image.rectTransform;
        rect.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, UITypeStyle style)
    {
        GameObject go = UIRect(name, parent);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        UITheme.Apply(text, style);
        return text;
    }

    private static Button CreateButton(string name, Transform parent, string label, Color color)
    {
        GameObject go = UIRect(name, parent, typeof(Image), typeof(Button));
        Button button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        TMP_Text text = CreateText("Label", go.transform, label, UITypeStyle.Caption);
        Stretch(text.rectTransform);
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        UITheme.StyleButton(button, color, UITheme.TextPrimary);
        return button;
    }

    private static GameObject UIRect(string name, Transform parent, params System.Type[] components)
    {
        GameObject go = new(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        foreach (System.Type component in components)
            if (component != typeof(RectTransform)) go.AddComponent(component);
        return go;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static void SetTopRect(RectTransform rect, float x, float y, float width, float height)
    {
        SetRect(rect, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, height));
    }

    private static void Stretch(RectTransform rect)
        => Stretch(rect, Vector2.zero, Vector2.zero);

    private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
    }
}

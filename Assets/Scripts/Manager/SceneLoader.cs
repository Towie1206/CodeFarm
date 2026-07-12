// ═══════════════════════════════════════════════════════════════
// SceneLoader.cs  –  Fade transition + scene loading
// ═══════════════════════════════════════════════════════════════
// SETUP: Chỉ cần đặt 1 lần trong MainMenu scene:
//   1. Hierarchy → Create Empty → đặt tên "SceneLoader"
//   2. Add Component → SceneLoader
//   3. KHÔNG cần đặt ở scene khác – nó tự DontDestroyOnLoad
//
// DÙNG Ở BẤT KỲ ĐÂU:
//   SceneLoader.Load("GameScene");
//   SceneLoader.Load("LevelSelect");
// ═══════════════════════════════════════════════════════════════
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    // Thời gian fade in/out (giây)
    [Header("Fade Settings")]
    public float fadeOutDuration = 0.35f;
    public float fadeInDuration = 0.45f;
    public float delayAfterLoad = 0.08f;  // chờ scene setup xong rồi mới fade in

    // ── Internal ─────────────────────────────────────────────────
    private CanvasGroup _cg;
    private bool _busy;

    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        // Singleton guard
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildFadeCanvas();

        // Đăng ký: mỗi khi scene load xong → fade in
        SceneManager.sceneLoaded += OnSceneLoaded;

        // Lần đầu mở app: fade in từ màn đen
        _cg.alpha = 1f;
        StartCoroutine(FadeRoutine(1f, 0f, fadeInDuration));
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // ─────────────────────────────────────────────────────────────
    #region Public API

    /// <summary>Fade out → load scene → fade in.</summary>
    public static void Load(string sceneName)
    {
        // Tự tạo nếu chưa có (ví dụ: test trực tiếp từ GameScene trong editor)
        if (Instance == null)
        {
            var go = new GameObject("SceneLoader");
            go.AddComponent<SceneLoader>();
            // Awake() sẽ chạy ngay, set Instance
        }
        Instance.StartCoroutine(Instance.LoadRoutine(sceneName));
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Coroutines

    private IEnumerator LoadRoutine(string sceneName)
    {
        if (_busy) yield break;
        _busy = true;

        // Fade to black
        yield return FadeRoutine(0f, 1f, fadeOutDuration);

        // Load scene (synchronous đủ cho WebGL)
        SceneManager.LoadScene(sceneName);
        // OnSceneLoaded sẽ xử lý fade in
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(FadeInAfterLoad());
    }

    private IEnumerator FadeInAfterLoad()
    {
        // Đợi scene setup xong (1 frame + delay)
        yield return null;
        yield return new WaitForSecondsRealtime(delayAfterLoad);

        yield return FadeRoutine(1f, 0f, fadeInDuration);
        _busy = false;
    }

    private IEnumerator FadeRoutine(float from, float to, float duration)
    {
        // blocksRaycasts khi màn đen để tránh click nhầm trong lúc chuyển scene
        _cg.blocksRaycasts = true;
        _cg.alpha = from;

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            _cg.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }

        _cg.alpha = to;
        _cg.blocksRaycasts = (to > 0.01f); // chỉ block khi đang đen
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Build fade canvas

    private void BuildFadeCanvas()
    {
        // Canvas riêng biệt với sortingOrder cao → luôn nằm trên mọi thứ
        var canvasGO = new GameObject("FadeCanvas");
        canvasGO.transform.SetParent(transform);

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        canvasGO.AddComponent<GraphicRaycaster>();

        _cg = canvasGO.AddComponent<CanvasGroup>();
        _cg.alpha = 0f;
        _cg.blocksRaycasts = false;
        _cg.interactable = false;

        // Hình chữ nhật đen che toàn màn hình
        var bg = new GameObject("FadeBG", typeof(RectTransform));
        bg.transform.SetParent(canvasGO.transform, false);
        var rt = bg.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
        var img = bg.AddComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = true;
    }

    #endregion
}
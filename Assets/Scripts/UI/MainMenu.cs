using UnityEngine;
using UnityEngine.SceneManagement; // Bắt buộc phải có dòng này để load scene
using UnityEngine.UI;
using TMPro;

public class MainMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public Button resumeButton;
    public Button exitButton;
    public Button reset;

    public GameObject pic;
    private bool isPaused = false;
    private bool _managesPausePanel;
    // Hàm này sẽ được gọi khi bấm nút
    private void Start()
    {
        // Sandbox currently contains more than one legacy MainMenu component
        // pointing at the same pause panel. Only one of them may build/control
        // the runtime pause UI, otherwise the title, shell and volume slider are
        // duplicated on top of each other.
        if (pausePanel != null)
        {
            PauseUIRuntimeOwner owner = pausePanel.GetComponent<PauseUIRuntimeOwner>();
            if (owner == null) owner = pausePanel.AddComponent<PauseUIRuntimeOwner>();
            _managesPausePanel = owner.TryClaim(this);

            if (!_managesPausePanel)
                return;

            pausePanel.SetActive(false);
        }

        // Gắn sự kiện click cho các nút
        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitToMainMenu);
        if (reset != null)
            reset.onClick.AddListener(ResetDataAndStartGame);

        // FIX: SoundManager tu bootstrap bang code, khong co GameObject
        // nao dat san trong Editor de chinh volume qua Inspector. Tao
        // slider ngay trong pausePanel de nguoi choi tu dieu chinh am
        // luong trong luc choi, khong can setup gi them.
        BuildVolumeSlider();
        ApplyVisualTheme();
    }
    public void StartGame()
    {
        // Lan dau choi -> Tutorial. Da choi roi -> LevelSelect.
        bool hasPlayed = PlayerPrefs.HasKey("CF_HasPlayed");
        if (!hasPlayed)
        {
            PlayerPrefs.SetInt("CF_HasPlayed", 1);
            PlayerPrefs.Save();
            SceneLoader.Load("Tutorial");
        }
        else
        {
            SceneLoader.Load("LevelSelect");
        }
    }
    public void Update()
    {
        if (pausePanel == null || !_managesPausePanel) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }
    public void PauseGame()
    {
        if (pausePanel != null && !_managesPausePanel) return;

        isPaused = true;
        if (pausePanel != null)
        {
            // The stats panel and other runtime HUD elements are instantiated
            // after the scene pause panel. Move the overlay to the front every
            // time it opens so no HUD can render through it.
            pausePanel.transform.SetAsLastSibling();
            pausePanel.SetActive(true);
        }

        // Tạm dừng thời gian trong game (các cây trồng sẽ ngừng lớn, drone ngừng bay)
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        if (pausePanel != null && !_managesPausePanel) return;

        isPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);

        // Khôi phục lại thời gian
        Time.timeScale = 1f;
    }

    public void ExitToMainMenu()
    {
        // Quan trọng: Phải khôi phục Time.timeScale về 1 trước khi load scene mới.
        // Nếu không, scene MainMenu cũng sẽ bị đóng băng.
        Time.timeScale = 1f;

        // Lưu game trước khi thoát (Tùy chọn)
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SaveGame();
        }

        // Chuyen ve man hinh chinh (co fade qua SceneLoader)
        SceneLoader.Load("MainMenu");
    }

    public void ExitGame()
    {
        Application.Quit();
    }

    public void OpenPic()
    {
        if (SceneManager.GetActiveScene().name == "Book")
        {
            SceneLoader.Load("MainMenu");
        }
        else
            SceneLoader.Load("Book");
    }
    public void ResetDataAndStartGame()
    {
        // FIX: truoc day HARDCODE xoa save chinh ("CodeFarm_Save_v1") va
        // nhay vao Tutorial du dang o scene nao. Bam trong Sandbox thi xoa
        // NHAM save (Sandbox dung key rieng "CodeFarm_Save_Sandbox_v1"),
        // va bi day sang Tutorial thay vi o lai Sandbox. Gio tu nhan biet
        // dang o scene nao de xoa dung key + quay lai dung scene.
        bool isSandbox = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Sandbox";

        string message = isSandbox
            ? "Thao tac nay se xoa TOAN BO du lieu Sandbox (tai nguyen, unlock, " +
              "trang thai farm). KHONG anh huong tien trinh hoc chinh. KHONG THE hoan tac."
            : "Thao tac nay se xoa TAT CA tien trinh hoc tap, tai nguyen da " +
              "thu thap va cac moc mo khoa Research. KHONG THE hoan tac.";

        ConfirmDialog.Show(
            transform,
            "Xoa toan bo tien trinh?",
            message,
            onConfirm: () =>
            {
                if (isSandbox)
                {
                    Debug.Log("Da xoa du lieu Sandbox. Dang tai lai Sandbox...");
                    PlayerPrefs.DeleteKey("CodeFarm_Save_Sandbox_v1");
                    PlayerPrefs.Save();
                    SceneLoader.Load("Sandbox");
                }
                else
                {
                    Debug.Log("Da xoa du lieu cu. Dang tai lai tu Tutorial...");
                    PlayerPrefs.DeleteKey("CodeFarm_Save_v1");
                    PlayerPrefs.DeleteKey("HighestLevel");
                    PlayerPrefs.DeleteKey("CF_TutorialDone");
                    PlayerPrefs.DeleteKey("CF_HasPlayed");
                    PlayerPrefs.Save();
                    SceneLoader.Load("Tutorial");
                }
            });
    }

    // ─────────────────────────────────────────────────────────────
    #region Volume slider (tu dung bang code, khong can setup Editor)

    [ContextMenu("Authoring/Build Pause UI Hierarchy")]
    public void BuildAuthoredPauseHierarchy()
    {
        if (Application.isPlaying || pausePanel == null) return;
        BuildVolumeSlider();
        ApplyPauseTheme();
        pausePanel.SetActive(false);
    }

    private void BuildVolumeSlider()
    {
        if (pausePanel == null) return;
        Transform existing = pausePanel.transform.Find("VolumePanel");
        if (existing != null)
        {
            WireVolumePanel(existing);
            return;
        }

        GameObject container = new GameObject("VolumePanel", typeof(RectTransform));
        container.transform.SetParent(pausePanel.transform, false);
        RectTransform containerRT = container.GetComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0.5f, 0.5f);
        containerRT.anchorMax = new Vector2(0.5f, 0.5f);
        containerRT.pivot = new Vector2(0.5f, 0.5f);
        containerRT.anchoredPosition = new Vector2(0, -205);
        containerRT.sizeDelta = new Vector2(240, 56);

        // Nhan hien % am luong hien tai
        GameObject labelGO = new GameObject("Label", typeof(RectTransform));
        labelGO.transform.SetParent(container.transform, false);
        RectTransform labelRT = labelGO.GetComponent<RectTransform>();
        labelRT.anchorMin = new Vector2(0, 1);
        labelRT.anchorMax = new Vector2(1, 1);
        labelRT.pivot = new Vector2(0.5f, 1);
        labelRT.anchoredPosition = Vector2.zero;
        labelRT.sizeDelta = new Vector2(0, 22);

        TextMeshProUGUI labelTxt = labelGO.AddComponent<TextMeshProUGUI>();
        float startVolume = Application.isPlaying
            ? SoundManager.Instance.volume
            : PlayerPrefs.GetFloat("CF_Volume", 0.45f);
        int startPct = Mathf.RoundToInt(startVolume * 100);
        labelTxt.text = $"MASTER VOLUME  ·  {startPct}%";
        UITheme.Apply(labelTxt, UITypeStyle.Caption);
        labelTxt.alignment = TextAlignmentOptions.Center;
        labelTxt.color = UITheme.TextSecondary;

        // Thanh truot Slider - dung dung cau truc Unity yeu cau:
        // Background, Fill Area > Fill, Handle Slide Area > Handle
        GameObject sliderGO = new GameObject("Slider", typeof(RectTransform));
        sliderGO.transform.SetParent(container.transform, false);
        RectTransform sliderRT = sliderGO.GetComponent<RectTransform>();
        sliderRT.anchorMin = new Vector2(0, 0);
        sliderRT.anchorMax = new Vector2(1, 0);
        sliderRT.pivot = new Vector2(0.5f, 0);
        sliderRT.anchoredPosition = Vector2.zero;
        sliderRT.sizeDelta = new Vector2(0, 20);

        Slider slider = sliderGO.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;

        // Background
        GameObject bgGO = new GameObject("Background", typeof(RectTransform));
        bgGO.transform.SetParent(sliderGO.transform, false);
        RectTransform bgRT = bgGO.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
        Image bgImg = bgGO.AddComponent<Image>();
        bgImg.color = UITheme.Editor;

        // Fill Area > Fill
        GameObject fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaGO.transform.SetParent(sliderGO.transform, false);
        RectTransform fillAreaRT = fillAreaGO.GetComponent<RectTransform>();
        fillAreaRT.anchorMin = new Vector2(0, 0.25f);
        fillAreaRT.anchorMax = new Vector2(1, 0.75f);
        fillAreaRT.offsetMin = new Vector2(5, 0);
        fillAreaRT.offsetMax = new Vector2(-5, 0);

        GameObject fillGO = new GameObject("Fill", typeof(RectTransform));
        fillGO.transform.SetParent(fillAreaGO.transform, false);
        RectTransform fillRT = fillGO.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = fillRT.offsetMax = Vector2.zero;
        Image fillImg = fillGO.AddComponent<Image>();
        fillImg.color = UITheme.DroneCyan;
        slider.fillRect = fillRT;

        // Handle Slide Area > Handle
        GameObject handleAreaGO = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleAreaGO.transform.SetParent(sliderGO.transform, false);
        RectTransform handleAreaRT = handleAreaGO.GetComponent<RectTransform>();
        handleAreaRT.anchorMin = Vector2.zero; handleAreaRT.anchorMax = Vector2.one;
        handleAreaRT.offsetMin = new Vector2(10, 0);
        handleAreaRT.offsetMax = new Vector2(-10, 0);

        GameObject handleGO = new GameObject("Handle", typeof(RectTransform));
        handleGO.transform.SetParent(handleAreaGO.transform, false);
        RectTransform handleRT = handleGO.GetComponent<RectTransform>();
        handleRT.sizeDelta = new Vector2(16, 16);
        Image handleImg = handleGO.AddComponent<Image>();
        handleImg.color = UITheme.TextPrimary;
        slider.handleRect = handleRT;
        slider.targetGraphic = handleImg;

        // Dat gia tri BAN DAU sau khi da co du fillRect/handleRect
        // (Unity Slider can cac Rect nay ton tai truoc khi set .value
        // de hien thi dung vi tri ngay tu dau, khong bi giat 1 frame)
        slider.value = startVolume;

        // Keo slider -> doi + luu volume, cap nhat nhan %
        slider.onValueChanged.AddListener((v) =>
        {
            SoundManager.Instance.SetVolume(v);
            labelTxt.text = $"MASTER VOLUME  ·  {Mathf.RoundToInt(v * 100)}%";
        });
    }

    private static void WireVolumePanel(Transform panel)
    {
        Slider slider = panel.GetComponentInChildren<Slider>(true);
        TMP_Text label = panel.Find("Label")?.GetComponent<TMP_Text>();
        if (slider == null || label == null) return;

        float value = Application.isPlaying
            ? SoundManager.Instance.volume
            : PlayerPrefs.GetFloat("CF_Volume", 0.45f);
        slider.SetValueWithoutNotify(value);
        label.text = $"MASTER VOLUME  ·  {Mathf.RoundToInt(value * 100)}%";
        slider.onValueChanged.RemoveAllListeners();
        slider.onValueChanged.AddListener(v =>
        {
            if (Application.isPlaying) SoundManager.Instance.SetVolume(v);
            label.text = $"MASTER VOLUME  ·  {Mathf.RoundToInt(v * 100)}%";
        });
    }

    private void ApplyVisualTheme()
    {
        if (pausePanel != null)
            ApplyPauseTheme();
    }

    private void ApplyPauseTheme()
    {
        RectTransform overlayRect = pausePanel.GetComponent<RectTransform>();
        if (overlayRect != null)
        {
            // The legacy pause root was authored at 0.75 scale. Because it is
            // also the fullscreen dimmer, that made the whole menu tiny and
            // left a second panel-shaped rectangle behind the real card.
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlayRect.localScale = Vector3.one;
        }

        Image overlay = pausePanel.GetComponent<Image>();
        if (overlay != null)
        {
            overlay.color = UITheme.WithAlpha(UITheme.Canvas, 0.86f);
            overlay.sprite = null;
            overlay.type = Image.Type.Simple;
            overlay.preserveAspect = false;
        }

        Transform existingShell = pausePanel.transform.Find("PauseShell");
        if (existingShell != null)
        {
            RectTransform shellRect = existingShell as RectTransform;
            if (shellRect != null)
            {
                shellRect.anchorMin = shellRect.anchorMax = shellRect.pivot =
                    new Vector2(0.5f, 0.5f);
                shellRect.anchoredPosition = Vector2.zero;
                shellRect.sizeDelta = new Vector2(420f, 520f);
                shellRect.localScale = Vector3.one;
            }

            Image existingShellImage = existingShell.GetComponent<Image>();
            if (existingShellImage != null)
            {
                existingShellImage.color = UITheme.Panel;
                existingShellImage.sprite = null;
                existingShellImage.type = Image.Type.Simple;
                existingShellImage.raycastTarget = false;
            }

            UIThemeMotion motion = pausePanel.GetComponent<UIThemeMotion>() ??
                pausePanel.AddComponent<UIThemeMotion>();
            motion.Prepare(shellRect);
            StylePauseButton(resumeButton, "RESUME", UITheme.DroneCyan, UITheme.Editor);
            StylePauseButton(exitButton, "EXIT TO MENU", UITheme.Surface, UITheme.TextPrimary);
            StylePauseButton(reset, "RESET PROGRESS", UITheme.WithAlpha(UITheme.Danger, 0.75f), UITheme.TextPrimary);
            return;
        }

        GameObject shell = new GameObject("PauseShell", typeof(RectTransform), typeof(Image), typeof(Outline));
        shell.transform.SetParent(pausePanel.transform, false);
        shell.transform.SetAsFirstSibling();
        RectTransform shellRT = shell.GetComponent<RectTransform>();
        shellRT.anchorMin = shellRT.anchorMax = shellRT.pivot = new Vector2(0.5f, 0.5f);
        shellRT.anchoredPosition = Vector2.zero;
        shellRT.sizeDelta = new Vector2(420, 520);
        Image shellImage = shell.GetComponent<Image>();
        shellImage.color = UITheme.Panel;
        shellImage.raycastTarget = false;
        Outline shellBorder = shell.GetComponent<Outline>();
        shellBorder.effectColor = UITheme.Border;
        shellBorder.effectDistance = new Vector2(1f, -1f);
        pausePanel.AddComponent<UIThemeMotion>().Prepare(shellRT);

        TMP_Text title = null;
        foreach (TMP_Text candidate in pausePanel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (candidate.GetComponentInParent<Button>() != null ||
                candidate.text.IndexOf("PAUSED", System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            if (title == null)
                title = candidate;
            else
                candidate.gameObject.SetActive(false);
        }

        GameObject titleGO;
        if (title == null)
        {
            titleGO = new GameObject("PauseTitle", typeof(RectTransform));
            titleGO.transform.SetParent(pausePanel.transform, false);
            title = titleGO.AddComponent<TextMeshProUGUI>();
        }
        else
        {
            titleGO = title.gameObject;
            titleGO.name = "PauseTitle";
            titleGO.transform.SetParent(pausePanel.transform, false);
        }

        RectTransform titleRT = titleGO.GetComponent<RectTransform>();
        titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 0.5f);
        titleRT.anchoredPosition = new Vector2(0, 195);
        titleRT.sizeDelta = new Vector2(340, 42);
        title.text = "SYSTEM PAUSED";
        title.alignment = TextAlignmentOptions.Center;
        UITheme.Apply(title, UITypeStyle.Display);
        title.color = UITheme.TextPrimary;

        StylePauseButton(resumeButton, "RESUME", UITheme.DroneCyan, UITheme.Editor);
        StylePauseButton(exitButton, "EXIT TO MENU", UITheme.Surface, UITheme.TextPrimary);
        StylePauseButton(reset, "RESET PROGRESS", UITheme.WithAlpha(UITheme.Danger, 0.75f), UITheme.TextPrimary);

        foreach (TMP_Text text in pausePanel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text == title) continue;
            if (text.GetComponentInParent<Button>() == null && text.gameObject.name != "Label")
                UITheme.Apply(text, UITypeStyle.Body);
        }
    }

    private static void StylePauseButton(Button button, string label, Color color, Color textColor)
    {
        if (button == null) return;
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = label;
        UITheme.StyleButton(button, color, textColor);
    }

    #endregion
}

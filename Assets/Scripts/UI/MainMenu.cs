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
    private bool isOpen = false;

    private bool isPaused = false;
    // Hàm này sẽ được gọi khi bấm nút
    private void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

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
        isPaused = true;
        if (pausePanel != null) pausePanel.SetActive(true);

        // Tạm dừng thời gian trong game (các cây trồng sẽ ngừng lớn, drone ngừng bay)
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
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

    private void BuildVolumeSlider()
    {
        if (pausePanel == null) return;

        GameObject container = new GameObject("VolumePanel", typeof(RectTransform));
        container.transform.SetParent(pausePanel.transform, false);
        RectTransform containerRT = container.GetComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0.5f, 0f);
        containerRT.anchorMax = new Vector2(0.5f, 0f);
        containerRT.pivot = new Vector2(0.5f, 0f);
        containerRT.anchoredPosition = new Vector2(0, 24);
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
        int startPct = Mathf.RoundToInt(SoundManager.Instance.volume * 100);
        labelTxt.text = $"Am luong: {startPct}%";
        labelTxt.fontSize = 14;
        labelTxt.alignment = TextAlignmentOptions.Center;
        labelTxt.color = Color.white;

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
        bgImg.color = new Color(0.2f, 0.2f, 0.25f);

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
        fillImg.color = new Color(0.35f, 0.65f, 0.35f);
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
        handleImg.color = Color.white;
        slider.handleRect = handleRT;
        slider.targetGraphic = handleImg;

        // Dat gia tri BAN DAU sau khi da co du fillRect/handleRect
        // (Unity Slider can cac Rect nay ton tai truoc khi set .value
        // de hien thi dung vi tri ngay tu dau, khong bi giat 1 frame)
        slider.value = SoundManager.Instance.volume;

        // Keo slider -> doi + luu volume, cap nhat nhan %
        slider.onValueChanged.AddListener((v) =>
        {
            SoundManager.Instance.SetVolume(v);
            labelTxt.text = $"Am luong: {Mathf.RoundToInt(v * 100)}%";
        });
    }

    #endregion
}

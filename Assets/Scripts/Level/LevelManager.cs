// ═══════════════════════════════════════════════════════════════
// LevelManager.cs  –  Quản lý level hiện tại + theo dõi objective
// ═══════════════════════════════════════════════════════════════
// SETUP:
//   1. GameScene & Tutorial scene: tạo Empty "LevelManager"
//   2. Add Component → LevelManager
//   3. Inspector: gán scriptingEngine, inventory, gridManager
//   4. startLevelId: GameScene=1, Tutorial=0
// ═══════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Level Config")]
    [Tooltip("Level mặc định nếu không có SelectedLevelId (set từ LevelSelect)")]
    public int startLevelId = 1;

    public static int SelectedLevelId = -1;   // -1 = dùng startLevelId

    [Header("References")]
    public ScriptingEngine scriptingEngine;
    public InventorySystem inventory;
    public GridManager gridManager;

    public Action<Objective> OnObjectiveUpdated;
    public Action<LevelDef> OnLevelComplete;
    public Action<LevelDef> OnTimeUp;
    public Action<float> OnTimerUpdated;

    public LevelDef CurrentLevel { get; private set; }
    public bool IsComplete { get; private set; }
    public float TimeRemaining { get; private set; }

    private readonly HashSet<EntityType> _harvestedTypes = new HashSet<EntityType>();
    private int _totalHarvestCount = 0;
    private bool _timerRunning = false;
    private bool _timeUpFired = false;

    private Action<ItemType, float> _invDelegate;

    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        int levelId = SelectedLevelId >= 0 ? SelectedLevelId : startLevelId;
        SelectedLevelId = -1;
        LoadLevel(levelId);
    }

    private void OnDestroy() => UnsubscribeAll();

    // ─────────────────────────────────────────────────────────────
    #region Load & Setup

    public void LoadLevel(int id)
    {
        var def = LevelData.Get(id);
        if (def == null)
        {
            Debug.LogError($"[LevelManager] Level {id} không tồn tại!");
            return;
        }

        CurrentLevel = def;
        IsComplete = false;
        _timerRunning = false;
        _timeUpFired = false;
        _harvestedTypes.Clear();
        _totalHarvestCount = 0;

        def.objectives.ForEach(o => { o.current = 0; o.completed = false; });

        if (gridManager != null && def.worldSize != gridManager.WorldSize)
            gridManager.Resize(def.worldSize);

        if (!string.IsNullOrEmpty(def.defaultCode))
            StartCoroutine(SetCodeNextFrame(def.defaultCode));

        SubscribeAll();

        // FIX: kinh tế (Hay/Wood/Carrot...) cộng dồn xuyên suốt các level
        // theo thiết kế game, KHÔNG reset khi sang level mới. Nhưng nếu chỉ
        // reset objective.current về 0 mà không đối chiếu lại tài nguyên
        // HIỆN CÓ, người chơi restart 1 level (hoặc quay lại level cũ) khi
        // ĐÃ CÓ SẴN đủ tài nguyên sẽ thấy progress SAI (hiện 0/30 dù đã có
        // 57 Hay) cho tới khi harvest thêm 1 lần mới cập nhật - nhìn như
        // nút "Chơi lại" không hoạt động đúng. Đồng bộ ngay lập tức.
        if (inventory != null)
        {
            foreach (var obj in def.objectives)
            {
                if (obj.type == ObjectiveType.Collect)
                {
                    obj.current = inventory.Get(obj.targetItem);
                    CheckObjective(obj);
                }
            }
        }

        if (def.timeLimit > 0)
        {
            TimeRemaining = def.timeLimit;
            _timerRunning = true;
        }

        Debug.Log($"[LevelManager] Loaded Level {id}: {def.title}");
    }

    private IEnumerator SetCodeNextFrame(string code)
    {
        yield return null; // đợi GameUI.Start() chạy xong trước
        var ui = FindObjectOfType<GameUI>();
        if (ui != null && ui.codeInput != null)
            ui.codeInput.text = code;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Subscribe / Unsubscribe

    private void SubscribeAll()
    {
        UnsubscribeAll();

        if (inventory != null)
        {
            _invDelegate = OnItemChanged;
            inventory.OnItemChanged += _invDelegate;
        }
        if (scriptingEngine != null)
        {
            scriptingEngine.OnFinished += OnScriptFinished;
            scriptingEngine.OnCodeRun += OnScriptCodeRun;
        }
    }

    private void UnsubscribeAll()
    {
        if (inventory != null && _invDelegate != null)
            inventory.OnItemChanged -= _invDelegate;
        if (scriptingEngine != null)
        {
            scriptingEngine.OnFinished -= OnScriptFinished;
            scriptingEngine.OnCodeRun -= OnScriptCodeRun;
        }
        _invDelegate = null;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Event Handlers

    private void OnItemChanged(ItemType item, float newAmount)
    {
        if (IsComplete || CurrentLevel == null) return;

        foreach (var obj in CurrentLevel.objectives)
        {
            if (obj.completed) continue;
            if (obj.type == ObjectiveType.Collect && obj.targetItem == item)
            {
                obj.current = newAmount;
                CheckObjective(obj);
            }
        }
    }

    private void OnScriptFinished()
    {
        if (IsComplete || CurrentLevel == null) return;

        foreach (var obj in CurrentLevel.objectives)
        {
            if (obj.completed) continue;
            if (obj.type == ObjectiveType.RunScript)
            {
                obj.current = 1;
                CheckObjective(obj);
            }
        }
    }

    /// <summary>Đếm số "def " trong code → tick ScriptLines objective.</summary>
    private void OnScriptCodeRun(string code)
    {
        if (IsComplete || CurrentLevel == null) return;

        foreach (var obj in CurrentLevel.objectives)
        {
            if (obj.completed) continue;
            if (obj.type != ObjectiveType.ScriptLines) continue;

            int defCount = 0;
            foreach (var line in code.Split('\n'))
                if (line.TrimStart().StartsWith("def ")) defCount++;

            obj.current = defCount;
            CheckObjective(obj);
        }
    }

    /// <summary>Gọi từ Drone.DoHarvest() mỗi khi harvest thành công.</summary>
    public void NotifyHarvest(EntityType plantType)
    {
        if (IsComplete || CurrentLevel == null) return;

        _totalHarvestCount++;
        _harvestedTypes.Add(plantType);

        foreach (var obj in CurrentLevel.objectives)
        {
            if (obj.completed) continue;
            switch (obj.type)
            {
                case ObjectiveType.HarvestCount:
                    obj.current = _totalHarvestCount;
                    CheckObjective(obj);
                    break;
                case ObjectiveType.PlantTypes:
                    obj.current = _harvestedTypes.Count;
                    CheckObjective(obj);
                    break;
            }
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Objective Checking

    private void CheckObjective(Objective obj)
    {
        if (obj.current >= obj.targetAmount)
        {
            obj.completed = true;
            obj.current = obj.targetAmount;
        }
        OnObjectiveUpdated?.Invoke(obj);
        CheckAllComplete();
    }

    private void CheckAllComplete()
    {
        bool allDone = true;
        foreach (var obj in CurrentLevel.objectives)
            if (!obj.completed) { allDone = false; break; }

        if (allDone && !IsComplete)
        {
            IsComplete = true;
            _timerRunning = false;
            Debug.Log($"[LevelManager] Level {CurrentLevel.id} COMPLETE!");
            StartCoroutine(CompleteDelay());
        }
    }

    private IEnumerator CompleteDelay()
    {
        yield return new WaitForSeconds(0.5f);
        SoundManager.Instance.PlayLevelComplete();
        OnLevelComplete?.Invoke(CurrentLevel);

        int highestUnlocked = PlayerPrefs.GetInt("HighestLevel", 0);
        int next = CurrentLevel.id + 1;
        if (next > highestUnlocked)
            PlayerPrefs.SetInt("HighestLevel", next);
        PlayerPrefs.Save();

        // Auto-save game state nếu đang trong GameScene (không phải Tutorial)
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Timer

    private void Update()
    {
        if (!_timerRunning || IsComplete) return;

        TimeRemaining -= Time.deltaTime;
        OnTimerUpdated?.Invoke(Mathf.Max(0f, TimeRemaining));

        if (TimeRemaining <= 0f && !_timeUpFired)
        {
            _timeUpFired = true;
            _timerRunning = false;
            TimeRemaining = 0f;

            // Dừng script đang chạy - không cho tiếp tục lén sau khi hết giờ
            if (scriptingEngine != null)
                scriptingEngine.Stop();

            Debug.Log($"[LevelManager] Level {CurrentLevel.id} - Hết giờ!");
            SoundManager.Instance.PlayTimeUp();
            OnTimeUp?.Invoke(CurrentLevel);
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Navigation

    public void GoToNextLevel()
    {
        if (CurrentLevel == null) return;
        int nextId = CurrentLevel.id + 1;
        var next = LevelData.Get(nextId);
        if (next != null)
        {
            SelectedLevelId = nextId;
            SceneLoader.Load(next.sceneName);
        }
        else
        {
            SceneLoader.Load("LevelSelect");
        }
    }

    public void RestartLevel()
    {
        SelectedLevelId = CurrentLevel.id;
        SceneLoader.Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void GoToLevelSelect() => SceneLoader.Load("LevelSelect");

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Helpers

    public bool IsLevelUnlocked(int id)
    {
        if (id == 0) return true;
        int highest = PlayerPrefs.GetInt("HighestLevel", 0);
        return id <= highest;
    }

    #endregion
}
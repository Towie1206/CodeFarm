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

[DefaultExecutionOrder(100)]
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
    public int SuccessfulMoveCount => _successfulMoveCount;
    public int MoveDirectionCount => _moveDirections.Count;

    private readonly HashSet<EntityType> _harvestedTypes = new HashSet<EntityType>();
    private readonly HashSet<Direction> _moveDirections = new HashSet<Direction>();
    private readonly Dictionary<ItemType, float> _lastItemAmounts = new Dictionary<ItemType, float>();
    private int _totalHarvestCount = 0;
    private int _successfulMoveCount = 0;
    private bool _timerRunning = false;
    private bool _timeUpFired = false;

    private Action<ItemType, float> _invDelegate;
    private UnlockSystem _unlockSystem;
    private Action<UnlockType, int> _unlockDelegate;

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
        _moveDirections.Clear();
        _lastItemAmounts.Clear();
        _totalHarvestCount = 0;
        _successfulMoveCount = 0;

        def.objectives.ForEach(o => { o.current = 0; o.completed = false; });

        if (def.mazeChallenge != null)
        {
            MazeManager maze = GameManager.Instance != null
                ? GameManager.Instance.mazeManager
                : null;
            if (maze == null || !maze.StartCampaignChallenge(def.mazeChallenge))
                Debug.LogError($"[LevelManager] Không thể khởi tạo mê cung cho Level {id}.");
        }
        else
        {
            // Replaying an earlier lesson may request a smaller board than the
            // persistent campaign farm. Lessons may expand that farm, but must
            // never discard tiles the player already earned and populated.
            if (gridManager != null && def.worldSize > gridManager.WorldSize)
                gridManager.Resize(def.worldSize);
        }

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
                    float currentAmount = inventory.Get(obj.targetItem);
                    _lastItemAmounts[obj.targetItem] = currentAmount;
                    obj.current = currentAmount;
                    CheckObjective(obj);
                }
            }
        }

        // Research goals must also reflect a previously saved farm the moment
        // a level opens; a player should never have to rebuy an unlock just to
        // make an already-earned lesson objective visible as complete.
        if (_unlockSystem != null)
        {
            foreach (var obj in def.objectives)
            {
                if (obj.type == ObjectiveType.ResearchUnlock)
                {
                    obj.current = _unlockSystem.NumUnlocked(obj.targetUnlock);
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
        var ui = FindAnyObjectByType<GameUI>();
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
        _unlockSystem = GameManager.Instance != null ? GameManager.Instance.unlocks : null;
        if (_unlockSystem != null)
        {
            _unlockDelegate = OnUnlockChanged;
            _unlockSystem.OnUnlockChanged += _unlockDelegate;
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
        if (_unlockSystem != null && _unlockDelegate != null)
            _unlockSystem.OnUnlockChanged -= _unlockDelegate;
        _invDelegate = null;
        _unlockDelegate = null;
        _unlockSystem = null;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Event Handlers

    private void OnItemChanged(ItemType item, float newAmount)
    {
        if (IsComplete || CurrentLevel == null) return;

        float previousAmount = _lastItemAmounts.TryGetValue(item, out float previous)
            ? previous
            : newAmount;

        foreach (var obj in CurrentLevel.objectives)
        {
            if (obj.completed) continue;
            if (obj.type == ObjectiveType.Collect && obj.targetItem == item)
            {
                obj.current = obj.countPositiveGains
                    ? obj.current + Mathf.Max(0f, newAmount - previousAmount)
                    : newAmount;
                CheckObjective(obj);
            }
        }

        // Spending must update the baseline too, otherwise the next Add()
        // would count the same balance twice.
        _lastItemAmounts[item] = newAmount;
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

    /// <summary>
    /// Cập nhật objective dựa trên AST của script đã parse thành công.
    /// Không dùng tìm chuỗi để comment hoặc code lỗi không thể hoàn thành
    /// một mục tiêu bài học.
    /// </summary>
    private void OnScriptCodeRun(string code)
    {
        if (IsComplete || CurrentLevel == null) return;

        int defCount = 0;
        int assignmentCount = 0;
        var functionCallCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        try
        {
            ProgramNode program = new ScriptParser().Parse(new ScriptLexer().Tokenize(code));
            CountLearningStatements(program.Stmts, ref defCount, ref assignmentCount);
            CountFunctionCalls(program, functionCallCounts);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[LevelManager] Khong the phan tich script cho objective: {exception.Message}");
            return;
        }

        foreach (var obj in CurrentLevel.objectives)
        {
            if (obj.completed) continue;
            switch (obj.type)
            {
                case ObjectiveType.ScriptLines:
                    obj.current = defCount;
                    CheckObjective(obj);
                    break;
                case ObjectiveType.VariableAssignments:
                    obj.current = assignmentCount;
                    CheckObjective(obj);
                    break;
                case ObjectiveType.ScriptFunctionCalls:
                    obj.current = !string.IsNullOrEmpty(obj.targetFunction) &&
                        functionCallCounts.TryGetValue(obj.targetFunction, out int calls)
                        ? calls : 0;
                    CheckObjective(obj);
                    break;
            }
        }
    }

    private void OnUnlockChanged(UnlockType unlock, int level)
    {
        if (IsComplete || CurrentLevel == null) return;

        foreach (var obj in CurrentLevel.objectives)
        {
            if (obj.completed || obj.type != ObjectiveType.ResearchUnlock || obj.targetUnlock != unlock)
                continue;

            obj.current = level;
            CheckObjective(obj);
        }
    }

    private static void CountLearningStatements(IEnumerable<ASTNode> statements,
        ref int defCount, ref int assignmentCount)
    {
        foreach (ASTNode statement in statements)
        {
            switch (statement)
            {
            case AssignNode:
            case AugAssignNode:
                assignmentCount++;
                break;
            case FuncDefNode function:
                defCount++;
                CountLearningStatements(function.Body.Stmts, ref defCount, ref assignmentCount);
                break;
            case IfNode conditional:
                foreach (var branch in conditional.Branches)
                    CountLearningStatements(branch.Body.Stmts, ref defCount, ref assignmentCount);
                if (conditional.ElseBody != null)
                    CountLearningStatements(conditional.ElseBody.Stmts, ref defCount, ref assignmentCount);
                break;
            case WhileNode loop:
                CountLearningStatements(loop.Body.Stmts, ref defCount, ref assignmentCount);
                break;
            case ForNode loop:
                CountLearningStatements(loop.Body.Stmts, ref defCount, ref assignmentCount);
                break;
            }

        }
    }

    /// <summary>
    /// Counts API calls from the parsed source tree, including calls inside
    /// conditions, arguments and assignments. This assesses a real use of an
    /// API such as measure(), rather than accepting a word in a comment.
    /// </summary>
    private static void CountFunctionCalls(ASTNode node, Dictionary<string, int> counts)
    {
        if (node == null) return;

        switch (node)
        {
            case ProgramNode program:
                foreach (ASTNode statement in program.Stmts) CountFunctionCalls(statement, counts);
                break;
            case BlockNode block:
                foreach (ASTNode statement in block.Stmts) CountFunctionCalls(statement, counts);
                break;
            case AssignNode assignment:
                CountFunctionCalls(assignment.Value, counts);
                break;
            case AugAssignNode assignment:
                CountFunctionCalls(assignment.Value, counts);
                break;
            case IndexAssignNode assignment:
                CountFunctionCalls(assignment.Obj, counts);
                CountFunctionCalls(assignment.Key, counts);
                CountFunctionCalls(assignment.Value, counts);
                break;
            case IfNode conditional:
                foreach (var branch in conditional.Branches)
                {
                    CountFunctionCalls(branch.Cond, counts);
                    CountFunctionCalls(branch.Body, counts);
                }
                CountFunctionCalls(conditional.ElseBody, counts);
                break;
            case WhileNode loop:
                CountFunctionCalls(loop.Cond, counts);
                CountFunctionCalls(loop.Body, counts);
                break;
            case ForNode loop:
                CountFunctionCalls(loop.Iterable, counts);
                CountFunctionCalls(loop.Body, counts);
                break;
            case FuncDefNode function:
                CountFunctionCalls(function.Body, counts);
                break;
            case ReturnNode returned:
                CountFunctionCalls(returned.Value, counts);
                break;
            case ExprStmtNode expression:
                CountFunctionCalls(expression.Expr, counts);
                break;
            case AttrNode attribute:
                CountFunctionCalls(attribute.Obj, counts);
                break;
            case IndexNode index:
                CountFunctionCalls(index.Obj, counts);
                CountFunctionCalls(index.Key, counts);
                break;
            case ListNode list:
                foreach (ASTNode item in list.Items) CountFunctionCalls(item, counts);
                break;
            case DictNode dictionary:
                foreach (ASTNode key in dictionary.Keys) CountFunctionCalls(key, counts);
                foreach (ASTNode value in dictionary.Values) CountFunctionCalls(value, counts);
                break;
            case BinOpNode operation:
                CountFunctionCalls(operation.Left, counts);
                CountFunctionCalls(operation.Right, counts);
                break;
            case UnaryOpNode operation:
                CountFunctionCalls(operation.Operand, counts);
                break;
            case CallNode call:
                if (call.Func is NameNode name && !string.IsNullOrEmpty(name.Name))
                {
                    counts.TryGetValue(name.Name, out int count);
                    counts[name.Name] = count + 1;
                }
                CountFunctionCalls(call.Func, counts);
                foreach (ASTNode argument in call.Args) CountFunctionCalls(argument, counts);
                break;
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

    /// <summary>
    /// Called only after Drone.DoMove has changed tile successfully. A blocked
    /// wall attempt consumes action time but does not advance these goals.
    /// </summary>
    public void NotifyMove(Direction direction, Vector2Int position)
    {
        if (IsComplete || CurrentLevel == null) return;

        _successfulMoveCount++;
        _moveDirections.Add(direction);
        MazeManager maze = GameManager.Instance != null
            ? GameManager.Instance.mazeManager
            : null;
        bool reachedTreasure = maze != null && maze.IsCampaignChallenge &&
            maze.GetEntityAt(position) == EntityType.Treasure;

        foreach (Objective obj in CurrentLevel.objectives)
        {
            if (obj.completed) continue;
            switch (obj.type)
            {
                case ObjectiveType.MoveCount:
                    obj.current = _successfulMoveCount;
                    CheckObjective(obj);
                    break;
                case ObjectiveType.MoveDirections:
                    obj.current = _moveDirections.Count;
                    CheckObjective(obj);
                    break;
                case ObjectiveType.ReachMazeTreasure when reachedTreasure:
                    obj.current = 1f;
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

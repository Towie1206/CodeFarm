// ═══════════════════════════════════════════════════════════════
// ScriptingEngine.cs  –  MonoBehaviour facade
// Nhận code text → chạy coroutine trên Drone
// ═══════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScriptingEngine : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Drone drone;   // giữ nguyên tên field để không mất tham chiếu đã gán sẵn trong Scene/Prefab

    // ── State ────────────────────────────────────────────────────
    public bool IsRunning { get; private set; }

    private Coroutine _runCoroutine;
    private ScriptInterpreter _interp;
    private DroneManager _droneManager;
    private int _lastExecutionLine = -1;

    // ── Events ───────────────────────────────────────────────────
    // FIX: dùng "event" thay vì field Action thường - tránh code bên ngoài
    // lỡ tay gán "=" đè mất hết các subscriber khác (chỉ += / -= được phép
    // từ ngoài class, đúng với mọi nơi đang subscribe trong project).
    public event Action<string> OnError;
    public event Action OnFinished;
    /// <summary>Ban ra sau khi script parse thanh cong, kem code text.
    /// LevelManager dung de kiem tra cac objective bai hoc.</summary>
    public event Action<string> OnCodeRun;
    /// <summary>Bắn ra mỗi khi script gọi print()/quick_print(). GameUI
    /// subscribe để hiện lên log box trong game (trước đây chỉ vào
    /// Debug.Log, không ai xem được trên bản build WebGL).</summary>
    public event Action<string> OnPrint;
    /// <summary>Emits the one-based source line currently being executed by
    /// the primary Drone, for the learner-facing code trace.</summary>
    public event Action<int> OnLineExecuting;

    // ─────────────────────────────────────────────────────────────
    public void Run(string code)
    {
        if (IsRunning) Stop();

        _lastExecutionLine = -1;

        if (drone == null)
        {
            ReportError("[Lỗi thiết lập] Chưa gán Drone cho ScriptingEngine trong Inspector.");
            return;
        }

        SubscribeDroneManager();
        _runCoroutine = StartCoroutine(RunCoroutine(code));
    }

    public void Stop()
    {
        if (_runCoroutine != null) StopCoroutine(_runCoroutine);
        _runCoroutine = null;
        if (_droneManager != null) _droneManager.StopWorkers();
        UnsubscribeDroneManager();
        IsRunning = false;
    }

    // FIX: trước đây không có cleanup khi GameObject bị disable (không phải
    // destroy) giữa lúc script đang chạy - IsRunning/_runCoroutine bị "kẹt"
    // sai trạng thái vì Unity tự dừng coroutine nhưng field không được reset.
    private void OnDisable() => Stop();

    // ─────────────────────────────────────────────────────────────
    private IEnumerator RunCoroutine(string code)
    {
        IsRunning = true;
        string error = null;

        // ── 1. Lex ────────────────────────────────────────────
        List<Token> tokens = null;
        try
        {
            tokens = new ScriptLexer().Tokenize(code);
        }
        catch (Exception e)
        {
            error = $"[Lex error] {e.Message}";
        }

        if (error != null) { ReportError(error); yield break; }

        // ── 2. Parse ──────────────────────────────────────────
        ProgramNode ast = null;
        try
        {
            ast = new ScriptParser().Parse(tokens);
        }
        catch (Exception e)
        {
            error = $"[Parse error] {e.Message}";
        }

        if (error != null) { ReportError(error); yield break; }

        // Objective code chi duoc cap nhat sau khi lexer/parser da xac nhan
        // script hop le. Vong lap vo han van duoc ghi nhan truoc khi execute.
        OnCodeRun?.Invoke(code);

        // ── 3. Execute ────────────────────────────────────────
        _interp = new ScriptInterpreter(
            drone,
            msg => OnPrint?.Invoke(msg),
            ReportExecutingLine);
        IEnumerator exec = _interp.Execute(ast);

        while (true)
        {
            bool moved = false;
            try
            {
                moved = exec.MoveNext();
            }
            catch (Exception e)
            {
                // FIX: lỗi Parser đã có sẵn "at line N" trong message, nhưng
                // lỗi runtime (biến chưa khai báo, sai kiểu...) thì chưa có.
                // Đính kèm CurrentLine của interpreter để nhất quán - GameUI
                // dùng số dòng này để highlight đúng chỗ lỗi trong CodeInput.
                string msg = e.Message;
                if (!msg.Contains("at line") && _interp != null)
                    msg += $" at line {_interp.CurrentLine}";
                error = $"[Runtime error] {msg}";
                break;
            }
            if (!moved) break;
            yield return exec.Current;
        }

        if (error != null) ReportError(error);
        else
        {
            // A launcher may finish immediately after assigning worker
            // functions. Keep this run session alive until every worker has
            // also completed, so the Stop button and benchmark cover all
            // drones rather than only Drone #1.
            while (_droneManager != null && _droneManager.HasRunningWorkers)
                yield return null;

            Debug.Log("[ScriptingEngine] Script finished.");
            OnFinished?.Invoke();
            UnsubscribeDroneManager();
        }

        IsRunning = false;
    }

    private void ReportExecutingLine(int lineNumber)
    {
        if (lineNumber <= 0 || lineNumber == _lastExecutionLine) return;
        _lastExecutionLine = lineNumber;
        OnLineExecuting?.Invoke(lineNumber);
    }

    private void ReportError(string msg)
    {
        if (_droneManager != null) _droneManager.StopWorkers();
        Debug.LogError(msg);
        OnError?.Invoke(msg);
        IsRunning = false;
        UnsubscribeDroneManager();
    }

    private void SubscribeDroneManager()
    {
        UnsubscribeDroneManager();
        _droneManager = GameManager.Instance != null ? GameManager.Instance.droneManager : null;
        if (_droneManager == null) return;

        _droneManager.OnWorkerPrint += HandleWorkerPrint;
        _droneManager.OnWorkerError += HandleWorkerError;
    }

    private void UnsubscribeDroneManager()
    {
        if (_droneManager == null) return;
        _droneManager.OnWorkerPrint -= HandleWorkerPrint;
        _droneManager.OnWorkerError -= HandleWorkerError;
        _droneManager = null;
    }

    private void HandleWorkerPrint(int workerNumber, string message) =>
        OnPrint?.Invoke("[Drone #" + workerNumber + "] " + message);

    private void HandleWorkerError(int workerNumber, string message)
    {
        if (!IsRunning) return;
        Stop();
        ReportError("[Drone #" + workerNumber + "] " + message);
    }
}

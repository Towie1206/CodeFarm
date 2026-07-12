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
    public Drone drone;

    // ── State ────────────────────────────────────────────────────
    public bool IsRunning { get; private set; }

    private Coroutine _runCoroutine;
    private ScriptInterpreter _interp;

    // ── Events ───────────────────────────────────────────────────
    public Action<string> OnError;
    public Action OnFinished;
    /// <summary>Ban ra khi Run() bat dau, kem code text.
    /// LevelManager dung de dem def (ScriptLines objective).</summary>
    public Action<string> OnCodeRun;
    /// <summary>Bắn ra mỗi khi script gọi print()/quick_print(). GameUI
    /// subscribe để hiện lên log box trong game (trước đây chỉ vào
    /// Debug.Log, không ai xem được trên bản build WebGL).</summary>
    public Action<string> OnPrint;

    // ─────────────────────────────────────────────────────────────
    public void Run(string code)
    {
        if (IsRunning) Stop();
        OnCodeRun?.Invoke(code);
        _runCoroutine = StartCoroutine(RunCoroutine(code));
    }

    public void Stop()
    {
        if (_runCoroutine != null) StopCoroutine(_runCoroutine);
        _runCoroutine = null;
        IsRunning = false;
    }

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

        // ── 3. Execute ────────────────────────────────────────
        _interp = new ScriptInterpreter(drone, msg => OnPrint?.Invoke(msg));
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
        else { Debug.Log("[ScriptingEngine] Script finished."); OnFinished?.Invoke(); }

        IsRunning = false;
    }

    private void ReportError(string msg)
    {
        Debug.LogError(msg);
        OnError?.Invoke(msg);
        IsRunning = false;
    }
}
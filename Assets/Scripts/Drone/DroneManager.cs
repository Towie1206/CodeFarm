// DroneManager.cs
// Owns the persistent worker drones in the Sandbox. Each drone has an
// independent interpreter, but all of them intentionally share the same
// GridManager and InventorySystem so coordination remains a programming task.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DroneManager : MonoBehaviour
{
    private readonly List<Drone> _drones = new List<Drone>();
    private readonly Dictionary<Drone, Coroutine> _workers = new Dictionary<Drone, Coroutine>();

    private Drone _primaryDrone;
    private GridManager _grid;
    private bool _initialized;

    /// <summary>Raised with the worker number and its print() output.</summary>
    public event Action<int, string> OnWorkerPrint;

    /// <summary>Raised when a worker cannot complete its assigned function.</summary>
    public event Action<int, string> OnWorkerError;

    /// <summary>All physical drones, beginning with the original Drone #1.</summary>
    public IReadOnlyList<Drone> Drones => _drones;

    /// <summary>Number of physical drones currently available on the farm.</summary>
    public int DroneCount => _drones.Count;

    /// <summary>Number of drones the current Sandbox Research allows.</summary>
    public int Capacity
    {
        get
        {
            UnlockSystem unlocks = GameManager.Instance != null ? GameManager.Instance.unlocks : null;
            int extraDrones = unlocks != null ? unlocks.NumUnlocked(UnlockType.Drones) : 0;
            return Mathf.Max(1, extraDrones + 1);
        }
    }

    /// <summary>Whether an asynchronously running worker function still exists.</summary>
    public bool HasRunningWorkers => _workers.Count > 0;

    public void Initialize(Drone primaryDrone, GridManager grid)
    {
        if (_initialized) return;
        if (primaryDrone == null || grid == null)
        {
            Debug.LogError("[DroneManager] Missing the primary Drone or GridManager.");
            return;
        }

        _initialized = true;
        _primaryDrone = primaryDrone;
        _grid = grid;
        _drones.Add(primaryDrone);
        primaryDrone.name = "Drone #1";
    }

    /// <summary>
    /// Starts a named top-level function on an idle worker drone. Existing
    /// physical drones are reused after Stop; a clean new object is created
    /// only when a purchased worker slot has not yet been materialized.
    /// </summary>
    public bool TryRunWorker(ProgramNode program, string functionName)
    {
        if (!_initialized || program == null || string.IsNullOrEmpty(functionName)) return false;

        Drone worker = FindIdleWorker();
        if (worker == null && _drones.Count < Capacity)
            worker = CreateWorker();
        if (worker == null) return false;

        int workerNumber = _drones.IndexOf(worker) + 1;
        _workers[worker] = StartCoroutine(RunWorker(worker, workerNumber, program, functionName));
        return true;
    }

    /// <summary>Stops scripts, while preserving the unlocked physical drones for later runs and saves.</summary>
    public void StopWorkers()
    {
        foreach (Coroutine worker in _workers.Values)
            if (worker != null) StopCoroutine(worker);
        _workers.Clear();
    }

    /// <summary>Applies the normal speed Research tier to every drone, including idle workers.</summary>
    public void ApplySpeedUpgrade(int level)
    {
        foreach (Drone drone in _drones)
            if (drone != null) drone.ApplySpeedUpgrade(level);
    }

    /// <summary>Returns every drone to a deterministic tile after clear().</summary>
    public void ResetAllPositions()
    {
        for (int i = 0; i < _drones.Count; i++)
            if (_drones[i] != null) _drones[i].RestorePosition(GetDefaultPosition(i));
    }

    /// <summary>
    /// A partial maze is a bounded puzzle inside the farm. Bring every
    /// active worker to its entrance so no Drone is stranded outside the
    /// no-wrap movement rules when the overlay begins.
    /// </summary>
    public void MoveAllTo(Vector2Int position)
    {
        foreach (Drone drone in _drones)
            if (drone != null) drone.RestorePosition(ClampToWorld(position.x, position.y));
    }

    /// <summary>Creates serializable positions in a stable Drone #1..N order.</summary>
    public List<DroneStateSave> GetDroneStates()
    {
        List<DroneStateSave> result = new List<DroneStateSave>();
        foreach (Drone drone in _drones)
        {
            if (drone == null) continue;
            result.Add(new DroneStateSave { x = drone.Position.x, y = drone.Position.y });
        }
        return result;
    }

    /// <summary>
    /// Restores physical worker count and positions from a save. A missing
    /// list is an older single-drone save, which remains valid as Drone #1.
    /// The persisted count is clamped to owned Research capacity.
    /// </summary>
    public void RestoreDroneStates(List<DroneStateSave> states)
    {
        if (!_initialized) return;
        StopWorkers();

        int targetCount = states == null || states.Count == 0 ? 1 : states.Count;
        targetCount = Mathf.Clamp(targetCount, 1, Capacity);

        while (_drones.Count < targetCount)
            CreateWorker();

        while (_drones.Count > targetCount)
        {
            Drone last = _drones[_drones.Count - 1];
            _drones.RemoveAt(_drones.Count - 1);
            if (last != null && last != _primaryDrone) Destroy(last.gameObject);
        }

        for (int i = 0; i < _drones.Count; i++)
        {
            Vector2Int pos = states != null && i < states.Count
                ? ClampToWorld(states[i].x, states[i].y)
                : GetDefaultPosition(i);
            _drones[i].RestorePosition(pos);
        }
    }

    private Drone FindIdleWorker()
    {
        // Drone #1 is driven by the top-level script. Worker functions start
        // at Drone #2 so a parent can coordinate while workers farm.
        for (int i = 1; i < _drones.Count; i++)
        {
            Drone drone = _drones[i];
            if (drone != null && !_workers.ContainsKey(drone)) return drone;
        }
        return null;
    }

    private Drone CreateWorker()
    {
        if (_primaryDrone == null || _grid == null || _drones.Count >= Capacity) return null;

        GameObject workerObject = new GameObject("Drone #" + (_drones.Count + 1));
        workerObject.transform.SetParent(transform, false);
        Drone worker = workerObject.AddComponent<Drone>();
        worker.actionDuration = _primaryDrone.actionDuration;
        worker.Initialize(_grid, _drones.Count);
        worker.RestorePosition(GetDefaultPosition(_drones.Count));

        UnlockSystem unlocks = GameManager.Instance != null ? GameManager.Instance.unlocks : null;
        if (unlocks != null) worker.ApplySpeedUpgrade(unlocks.NumUnlocked(UnlockType.Speed));

        _drones.Add(worker);
        return worker;
    }

    private IEnumerator RunWorker(Drone drone, int workerNumber, ProgramNode program, string functionName)
    {
        ScriptInterpreter interpreter = new ScriptInterpreter(
            drone,
            message => OnWorkerPrint?.Invoke(workerNumber, message));

        string error = null;
        IEnumerator execution = interpreter.ExecuteFunction(program, functionName);
        while (true)
        {
            bool moved;
            try { moved = execution.MoveNext(); }
            catch (Exception exception)
            {
                error = exception.Message;
                if (!error.Contains("at line"))
                    error += " at line " + interpreter.CurrentLine;
                break;
            }

            if (!moved) break;
            yield return execution.Current;
        }

        _workers.Remove(drone);
        if (error != null)
            OnWorkerError?.Invoke(workerNumber, error);
    }

    private Vector2Int GetDefaultPosition(int droneIndex) =>
        ClampToWorld(droneIndex, 0);

    private Vector2Int ClampToWorld(int x, int y)
    {
        int worldSize = _grid != null ? Mathf.Max(1, _grid.WorldSize) : 1;
        return new Vector2Int(
            Mathf.Clamp(x, 0, worldSize - 1),
            Mathf.Clamp(y, 0, worldSize - 1));
    }
}

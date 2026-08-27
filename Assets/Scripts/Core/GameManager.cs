// GameManager.cs
using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    private const float MinResourcesForBestRate = 10f;
    public const float ResourceSupplyInterval = 10f;

    public static GameManager Instance { get; private set; }

    [Header("System References")]
    public GridManager gridManager;
    public InventorySystem inventory;
    public UnlockSystem unlocks;
    [Tooltip("Owns fixed farm-output trade offers and script-visible costs.")]
    public TradeSystem tradeSystem;
    public Drone drone;
    [Tooltip("Created on this GameObject at runtime when a scene has no explicit manager reference.")]
    public DroneManager droneManager;
    [Tooltip("Owns the optional Sandbox maze overlay and treasure state.")]
    public MazeManager mazeManager;
    [Tooltip("Owns the Dinosaur Hat apple, tail, and Bone conversion loop.")]
    public DinosaurManager dinosaurManager;
    public ScriptingEngine scriptingEngine;
    public SaveSystem saveSystem;

    [Header("Settings")]
    [Range(1, 32)]
    public int startWorldSize = 3;

    [Tooltip("Maximum side length the farm can reach through Research.")]
    [Range(1, 32)]
    public int maxWorldSize = 20;

    /// <summary>Raised after persistent Sandbox automation statistics change.</summary>
    public event Action OnFarmStatsChanged;

    private int _totalHarvests;
    private float _totalHarvestedResources;
    private readonly HashSet<EntityType> _harvestedCropTypes = new HashSet<EntityType>();
    private bool _benchmarkRunning;
    private float _benchmarkStartedAt;
    private float _benchmarkResourceStart;
    private float _lastRunResources;
    private float _lastRunDuration;
    private float _bestRunRate;
    private float _resourceSupplyElapsed;

    private void Awake()
    {
        // FIX: bỏ DontDestroyOnLoad → nó tạo ra object thừa gây log bị lặp
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (droneManager == null)
        {
            droneManager = GetComponent<DroneManager>();
            if (droneManager == null)
                droneManager = gameObject.AddComponent<DroneManager>();
        }

        if (mazeManager == null)
        {
            mazeManager = GetComponent<MazeManager>();
            if (mazeManager == null)
                mazeManager = gameObject.AddComponent<MazeManager>();
        }

        if (dinosaurManager == null)
        {
            dinosaurManager = GetComponent<DinosaurManager>();
            if (dinosaurManager == null)
                dinosaurManager = gameObject.AddComponent<DinosaurManager>();
        }

        if (tradeSystem == null)
        {
            tradeSystem = GetComponent<TradeSystem>();
            if (tradeSystem == null)
                tradeSystem = gameObject.AddComponent<TradeSystem>();
        }
    }

    private void Start()
    {
        gridManager.Initialize(startWorldSize);
        inventory.Initialize();
        unlocks.Initialize();
        drone.Initialize(gridManager, 0);
        droneManager.Initialize(drone, gridManager);
        mazeManager.Initialize(gridManager);
        dinosaurManager.Initialize(gridManager, inventory);
        // Load save sau khi tất cả systems sẵn sàng
        if (saveSystem != null) saveSystem.Load();
    }

    private void Update()
    {
        AdvanceResourceSupplies(Time.deltaTime);
    }

    /// <summary>
    /// Watering and Fertilizer Research deliver shared consumable tanks every
    /// ten seconds. Each additional level doubles that delivery, matching the
    /// resource-throughput loop rather than relying on random crop drops.
    /// Public for deterministic editor smoke coverage.
    /// </summary>
    public void AdvanceResourceSupplies(float elapsedSeconds)
    {
        if (elapsedSeconds <= 0f || inventory == null || unlocks == null) return;

        _resourceSupplyElapsed += elapsedSeconds;
        int deliveries = Mathf.FloorToInt(_resourceSupplyElapsed / ResourceSupplyInterval);
        if (deliveries <= 0) return;

        _resourceSupplyElapsed -= deliveries * ResourceSupplyInterval;
        AddResourceDeliveries(ItemType.Water, UnlockType.Watering, deliveries);
        AddResourceDeliveries(ItemType.Fertilizer, UnlockType.Fertilizer, deliveries);
    }

    private void AddResourceDeliveries(ItemType item, UnlockType unlock, int deliveries)
    {
        int level = unlocks.NumUnlocked(unlock);
        if (level <= 0) return;
        inventory.Add(item, deliveries * Mathf.Pow(2f, level - 1));
    }

    public int GetWorldSize() => gridManager.WorldSize;

    /// <summary>Total successful harvest actions recorded in this save slot.</summary>
    public int TotalHarvests => _totalHarvests;

    /// <summary>Total resource units earned from successful harvests in this save slot.</summary>
    public float TotalHarvestedResources => _totalHarvestedResources;

    /// <summary>Number of distinct crop types harvested in this save slot.</summary>
    public int HarvestedCropVariety => _harvestedCropTypes.Count;

    /// <summary>Whether an automation benchmark is currently measuring a script run.</summary>
    public bool IsBenchmarkRunning => _benchmarkRunning;

    /// <summary>Resources earned by the most recently ended automation run.</summary>
    public float LastRunResources => _lastRunResources;

    /// <summary>Duration in seconds of the most recently ended automation run.</summary>
    public float LastRunDuration => _lastRunDuration;

    /// <summary>Highest qualifying resource-per-second rate recorded in this save slot.</summary>
    public float BestRunRate => _bestRunRate;

    /// <summary>Returns the resources earned since the active benchmark began.</summary>
    public float CurrentRunResources => _benchmarkRunning
        ? Mathf.Max(0f, _totalHarvestedResources - _benchmarkResourceStart)
        : 0f;

    /// <summary>Returns the elapsed unscaled seconds for the active benchmark.</summary>
    public float CurrentRunDuration => _benchmarkRunning
        ? Mathf.Max(0f, Time.unscaledTime - _benchmarkStartedAt)
        : 0f;

    public void SaveGame() => saveSystem?.Save();

    /// <summary>Records a successful harvest and its resource drops for Sandbox statistics.</summary>
    public void RecordHarvest(EntityType cropType, List<ItemStack> drops)
    {
        if (drops == null || drops.Count == 0) return;

        float resources = 0f;
        foreach (ItemStack drop in drops)
            resources += Mathf.Max(0f, drop.amount);

        if (resources <= 0f) return;

        _totalHarvests++;
        _totalHarvestedResources += resources;
        if (cropType != EntityType.None)
            _harvestedCropTypes.Add(cropType);
        OnFarmStatsChanged?.Invoke();
    }

    /// <summary>Starts a new local benchmark for the script about to run.</summary>
    public void BeginAutomationBenchmark()
    {
        if (_benchmarkRunning) EndAutomationBenchmark();

        _benchmarkRunning = true;
        _benchmarkStartedAt = Time.unscaledTime;
        _benchmarkResourceStart = _totalHarvestedResources;
        OnFarmStatsChanged?.Invoke();
    }

    /// <summary>
    /// Ends the active benchmark and records a best qualifying resource rate
    /// only when the script did not terminate with an error.
    /// </summary>
    public void EndAutomationBenchmark(bool completedWithoutError = true)
    {
        if (!_benchmarkRunning) return;

        _lastRunResources = CurrentRunResources;
        _lastRunDuration = CurrentRunDuration;
        _benchmarkRunning = false;

        if (completedWithoutError && _lastRunResources >= MinResourcesForBestRate && _lastRunDuration > 0f)
            _bestRunRate = Mathf.Max(_bestRunRate, _lastRunResources / _lastRunDuration);

        OnFarmStatsChanged?.Invoke();
    }

    /// <summary>Restores persisted Farm Stats after the save slot is loaded.</summary>
    public void RestoreFarmStats(
        int totalHarvests,
        float totalResources,
        List<int> cropTypes,
        float lastRunResources,
        float lastRunDuration,
        float bestRunRate)
    {
        _totalHarvests = Mathf.Max(0, totalHarvests);
        _totalHarvestedResources = Mathf.Max(0f, totalResources);
        _lastRunResources = Mathf.Max(0f, lastRunResources);
        _lastRunDuration = Mathf.Max(0f, lastRunDuration);
        _bestRunRate = Mathf.Max(0f, bestRunRate);
        _benchmarkRunning = false;
        _harvestedCropTypes.Clear();

        if (cropTypes != null)
        {
            foreach (int cropType in cropTypes)
            {
                EntityType entity = (EntityType)cropType;
                if (entity != EntityType.None)
                    _harvestedCropTypes.Add(entity);
            }
        }

        OnFarmStatsChanged?.Invoke();
    }

    /// <summary>Returns crop types for serializing the persistent Farm Stats.</summary>
    public List<int> GetHarvestedCropTypes()
    {
        List<int> cropTypes = new List<int>();
        foreach (EntityType entity in _harvestedCropTypes)
            cropTypes.Add((int)entity);
        return cropTypes;
    }

    /// <summary>
    /// Expands the square farm by one row and one column when it has not
    /// reached the configured Sandbox limit.
    /// </summary>
    /// <returns><c>true</c> when the farm grew; otherwise <c>false</c>.</returns>
    public bool ExpandWorld()
    {
        // Maze wall indices are defined against one square board. Require a
        // player to finish/clear the puzzle before changing that board size.
        if (mazeManager != null && mazeManager.IsActive) return false;

        int cur = gridManager.WorldSize;
        if (cur >= maxWorldSize) return false;

        gridManager.Resize(cur + 1);
        return true;
    }

    public void ClearFarm()
    {
        if (mazeManager != null && mazeManager.IsCampaignChallenge)
        {
            dinosaurManager?.ClearForFarmReset();
            mazeManager.ResetCampaignChallenge();
            return;
        }
        if (mazeManager != null) mazeManager.ClearMaze();
        if (dinosaurManager != null) dinosaurManager.ClearForFarmReset();
        gridManager.Clear();
        if (droneManager != null) droneManager.ResetAllPositions();
        else drone.ResetPosition();
    }
}

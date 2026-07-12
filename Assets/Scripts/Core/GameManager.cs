// GameManager.cs
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("System References")]
    public GridManager gridManager;
    public InventorySystem inventory;
    public UnlockSystem unlocks;
    public Drone drone;
    public ScriptingEngine scriptingEngine;
    public SaveSystem saveSystem;

    [Header("Settings")]
    [Range(1, 8)]
    public int startWorldSize = 3;

    private void Awake()
    {
        // FIX: bỏ DontDestroyOnLoad → nó tạo ra object thừa gây log bị lặp
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        gridManager.Initialize(startWorldSize);
        inventory.Initialize();
        unlocks.Initialize();
        drone.Initialize(gridManager);
        // Load save sau khi tất cả systems sẵn sàng
        if (saveSystem != null) saveSystem.Load();
    }

    public int GetWorldSize() => gridManager.WorldSize;

    public void SaveGame() => saveSystem?.Save();

    public void ExpandWorld()
    {
        int cur = gridManager.WorldSize;
        if (cur < 8) gridManager.Resize(cur + 1);
    }

    public void ClearFarm()
    {
        gridManager.Clear();
        drone.ResetPosition();
    }
}
// ═══════════════════════════════════════════════════════════════
// SaveSystem.cs  –  Save / Load toàn bộ game state
// Dùng JsonUtility + PlayerPrefs → hoạt động trên WebGL
// ═══════════════════════════════════════════════════════════════
// SETUP:
//   1. Hierarchy → tạo Empty GameObject "SaveSystem"
//   2. Add Component → SaveSystem
//   3. GameManager Inspector → kéo SaveSystem vào slot "saveSystem"
//   4. Gọi saveSystem.Load() cuối GameManager.Start()
// ═══════════════════════════════════════════════════════════════
using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-50)]
public class SaveSystem : MonoBehaviour
{
    // FIX: Sandbox mode dung save slot RIENG, tach biet hoan toan voi
    // save cua Level 1-6. Neu dung chung 1 key, nguoi choi nghich trong
    // Sandbox (xoa farm, test bua) se ghi de mat save that cua tien trinh
    // level. SaveKey tu dong doi theo ten scene dang active.
    private const string SAVE_KEY_MAIN = "CodeFarm_Save_v1";
    private const string SAVE_KEY_SANDBOX = "CodeFarm_Save_Sandbox_v1";
    private const string INVALID_BACKUP_SUFFIX = "_InvalidBackup";
    private const int CURRENT_SAVE_VERSION = 9;
    private const int MAX_SUPPORTED_WORLD_SIZE = 32;
    // Sandbox giờ là phần thưởng sau khi xong curriculum (xem
    // LevelData.IsCurriculumComplete) - lần đầu vào Sandbox, kế thừa toàn bộ
    // tiến trình từ save chính, sau đó 2 bên phát triển độc lập (không đồng
    // bộ ngược lại save chính, để vẫn an toàn khi nghịch phá trong Sandbox).
    private const string SANDBOX_SEEDED_KEY = "CF_SandboxSeeded";
    private const int SANDBOX_INITIAL_WORLD_SIZE = 3;

    private static string SAVE_KEY =>
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Sandbox"
            ? SAVE_KEY_SANDBOX
            : SAVE_KEY_MAIN;
    private static bool PersistenceEnabled => ShouldPersistInScene(
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    private static bool CampaignMazeLessonActive =>
        LevelManager.Instance != null &&
        LevelManager.Instance.CurrentLevel != null &&
        LevelManager.Instance.CurrentLevel.mazeChallenge != null;
    private const float AUTO_SAVE_INTERVAL = 60f;   // giây

    // Events để UI subscribe ("Saved!" "Loaded!")
    public Action<string> OnSaved;
    public Action<string> OnLoaded;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // Tutorial is a repeatable, disposable lesson board. It must never
        // load or overwrite the persistent campaign farm.
        if (PersistenceEnabled)
            InvokeRepeating(nameof(AutoSave), AUTO_SAVE_INTERVAL, AUTO_SAVE_INTERVAL);
    }

    private void OnApplicationQuit() => Save();
    private void AutoSave() => Save();

    // ─────────────────────────────────────────────────────────────
    #region Public API

    public bool HasSave() => PersistenceEnabled && PlayerPrefs.HasKey(SAVE_KEY);

    public void Save()
    {
        if (!PersistenceEnabled)
        {
            Debug.Log("[Save] Tutorial uses a fresh, non-persistent farm.");
            return;
        }
        if (CampaignMazeLessonActive)
        {
            // The fixed challenge temporarily replaces the in-memory board.
            // Never let autosave, quit, or a menu action overwrite the farm
            // that was loaded before entering the lesson.
            Debug.Log("[Save] Campaign maze is disposable; persistent farm was left unchanged.");
            return;
        }

        try
        {
            var data = CollectSaveData();
            string json = JsonUtility.ToJson(data, prettyPrint: false);
            PlayerPrefs.SetString(SAVE_KEY, json);
            PlayerPrefs.Save();

            string msg = $"[Save] Saved at {DateTime.Now:HH:mm:ss}";
            Debug.Log(msg);
            OnSaved?.Invoke(msg);
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] Save failed: " + e.Message);
        }
    }

    public void Load()
    {
        if (!PersistenceEnabled)
        {
            Debug.Log("[Save] Tutorial is isolated from campaign persistence.");
            return;
        }

        if (SAVE_KEY == SAVE_KEY_SANDBOX)
            SeedSandboxFromMainIfNeeded();

        if (!HasSave())
        {
            Debug.Log("[Save] No save found – starting fresh.");
            return;
        }

        string json = PlayerPrefs.GetString(SAVE_KEY, "");
        if (string.IsNullOrWhiteSpace(json)) return;

        if (!TryDeserializeAndValidate(json, out GameSaveData data, out string reason))
        {
            QuarantineInvalidSave(json, reason);
            return;
        }

        try
        {
            ApplySaveData(data);

            string msg = $"[Save] Loaded save from {data.savedAt}";
            Debug.Log(msg);
            OnLoaded?.Invoke(msg);
        }
        catch (Exception e)
        {
            QuarantineInvalidSave(json, "apply failed: " + e.Message);
            Debug.LogError("[Save] Load failed: " + e.Message);
        }
    }

    public void DeleteSave()
    {
        if (!PersistenceEnabled) return;
        PlayerPrefs.DeleteKey(SAVE_KEY);
        PlayerPrefs.Save();
        Debug.Log("[Save] Save deleted.");
    }

    /// <summary>
    /// Lần đầu Load() trong scene Sandbox: sao chép inventory và Research
    /// từ save chính, nhưng tạo một farm mới. Nhờ vậy Sandbox kế thừa tiến
    /// trình người chơi đã kiếm được mà vẫn giữ được vòng lặp mở rộng farm.
    /// Sau lần seed đầu tiên, 2 save phát triển độc lập - nghịch phá trong
    /// Sandbox không bao giờ ảnh hưởng ngược lại save chính.
    /// </summary>
    private void SeedSandboxFromMainIfNeeded()
    {
        if (PlayerPrefs.HasKey(SANDBOX_SEEDED_KEY)) return;

        if (PlayerPrefs.HasKey(SAVE_KEY_MAIN))
        {
            string mainJson = PlayerPrefs.GetString(SAVE_KEY_MAIN, "");
            if (!string.IsNullOrEmpty(mainJson))
            {
                if (TryDeserializeAndValidate(mainJson, out GameSaveData seed, out string reason))
                {
                    // Sandbox is a new automation challenge, not a copied
                    // campaign board. Keep acquired resources/research, but
                    // reset the terrain and drone position. Expand research
                    // still grants its matching initial farm size.
                    seed.worldSize = GetSeedWorldSize(seed);
                    seed.droneX = 0;
                    seed.droneY = 0;
                    seed.drones = null;
                    seed.maze = null;
                    seed.tiles = new List<TileSave>();
                    seed.farmStats = new FarmStatsSave();

                    PlayerPrefs.SetString(
                        SAVE_KEY_SANDBOX,
                        JsonUtility.ToJson(seed, prettyPrint: false));
                    Debug.Log("[Save] Sandbox seeded with main inventory/research and a fresh farm (one-time).");
                }
                else
                {
                    Debug.LogWarning("[Save] Main save could not seed Sandbox; starting a fresh Sandbox farm. " + reason);
                }
            }
        }

        PlayerPrefs.SetInt(SANDBOX_SEEDED_KEY, 1);
        PlayerPrefs.Save();
    }

    private static int GetSeedWorldSize(GameSaveData seed)
    {
        int expandLevel = 0;
        for (int i = 0; i < seed.unlockKeys.Count; i++)
        {
            if ((UnlockType)seed.unlockKeys[i] == UnlockType.Expand)
            {
                expandLevel = seed.unlockVals[i];
                break;
            }
        }

        return SANDBOX_INITIAL_WORLD_SIZE + Mathf.Max(0, expandLevel);
    }

    private static bool ShouldPersistInScene(string sceneName)
        => !string.Equals(sceneName, "Tutorial", StringComparison.Ordinal);

    private static bool TryDeserializeAndValidate(
        string json, out GameSaveData data, out string reason)
    {
        data = null;
        reason = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            reason = "save payload is empty";
            return false;
        }

        try
        {
            data = JsonUtility.FromJson<GameSaveData>(json);
        }
        catch (Exception exception)
        {
            reason = "JSON parse failed: " + exception.Message;
            return false;
        }

        if (data == null)
        {
            reason = "JSON produced no save data";
            return false;
        }

        if (data.version < 0 || data.version > CURRENT_SAVE_VERSION)
        {
            reason = $"unsupported save version {data.version} (current {CURRENT_SAVE_VERSION})";
            return false;
        }
        if (data.worldSize < 1 || data.worldSize > MAX_SUPPORTED_WORLD_SIZE)
        {
            reason = $"invalid world size {data.worldSize}";
            return false;
        }
        if (!ValidateParallelLists(data.invKeys, data.invVals, "inventory", out reason) ||
            !ValidateParallelLists(data.unlockKeys, data.unlockVals, "research", out reason))
            return false;

        data.tiles = data.tiles ?? new List<TileSave>();
        for (int i = 0; i < data.invKeys.Count; i++)
        {
            if (!Enum.IsDefined(typeof(ItemType), data.invKeys[i]) ||
                !IsFinite(data.invVals[i]) || data.invVals[i] < 0f)
            {
                reason = $"invalid inventory entry at index {i}";
                return false;
            }
        }
        for (int i = 0; i < data.unlockKeys.Count; i++)
        {
            if (!Enum.IsDefined(typeof(UnlockType), data.unlockKeys[i]) || data.unlockVals[i] < 0)
            {
                reason = $"invalid research entry at index {i}";
                return false;
            }
        }
        for (int i = 0; i < data.tiles.Count; i++)
        {
            TileSave tile = data.tiles[i];
            if (tile == null || tile.x < 0 || tile.x >= data.worldSize ||
                tile.y < 0 || tile.y >= data.worldSize ||
                !Enum.IsDefined(typeof(GroundType), tile.groundType) ||
                (tile.entityType != -1 && !Enum.IsDefined(typeof(EntityType), tile.entityType)) ||
                !IsFinite(tile.elapsed) || tile.elapsed < 0f ||
                !IsFinite(tile.waterLevel) || tile.waterLevel < 0f)
            {
                reason = $"invalid tile entry at index {i}";
                return false;
            }
        }

        if (data.drones != null && data.drones.Count > 0)
        {
            foreach (DroneStateSave drone in data.drones)
            {
                if (drone == null || drone.x < 0 || drone.x >= data.worldSize ||
                    drone.y < 0 || drone.y >= data.worldSize)
                {
                    reason = "invalid drone position";
                    return false;
                }
            }
        }
        else if (data.droneX < 0 || data.droneX >= data.worldSize ||
                 data.droneY < 0 || data.droneY >= data.worldSize)
        {
            reason = "invalid legacy drone position";
            return false;
        }

        if (data.farmStats != null)
        {
            data.farmStats.harvestedCropTypes =
                data.farmStats.harvestedCropTypes ?? new List<int>();
            if (!IsFinite(data.farmStats.totalResources) ||
                !IsFinite(data.farmStats.lastRunResources) ||
                !IsFinite(data.farmStats.lastRunDuration) ||
                !IsFinite(data.farmStats.bestRunRate))
            {
                reason = "invalid farm statistics";
                return false;
            }
        }
        if (data.dinosaur != null)
            data.dinosaur.tail = data.dinosaur.tail ?? new List<DinosaurTailSave>();

        return true;
    }

    private static bool ValidateParallelLists<T>(
        List<int> keys, List<T> values, string label, out string reason)
    {
        if (keys == null || values == null || keys.Count != values.Count)
        {
            reason = label + " keys/values are missing or mismatched";
            return false;
        }
        reason = null;
        return true;
    }

    private static bool IsFinite(float value)
        => !float.IsNaN(value) && !float.IsInfinity(value);

    private void QuarantineInvalidSave(string json, string reason)
    {
        string key = SAVE_KEY;
        PlayerPrefs.SetString(key + INVALID_BACKUP_SUFFIX, json);
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        string message = "[Save] Invalid save was backed up and ignored: " + reason;
        Debug.LogError(message);
        OnLoaded?.Invoke(message);
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Collect (game → data)

    private GameSaveData CollectSaveData()
    {
        var gm = GameManager.Instance;
        var inv = gm.inventory;
        var ul = gm.unlocks;
        var gr = gm.gridManager;
        var dr = gm.drone;

        var data = new GameSaveData
        {
            version = CURRENT_SAVE_VERSION,
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            worldSize = gr.WorldSize,
            droneX = dr.Position.x,
            droneY = dr.Position.y,
            drones = gm.droneManager != null
                ? gm.droneManager.GetDroneStates()
                : new List<DroneStateSave>
                {
                    new DroneStateSave { x = dr.Position.x, y = dr.Position.y }
                },
            maze = gm.mazeManager != null ? gm.mazeManager.CaptureSave() : null,
            dinosaur = gm.dinosaurManager != null ? gm.dinosaurManager.CaptureSave() : null,
            sunflowerBonusSuppressed = gr.IsSunflowerBonusSuppressed,
            farmStats = new FarmStatsSave
            {
                totalHarvests = gm.TotalHarvests,
                totalResources = gm.TotalHarvestedResources,
                harvestedCropTypes = gm.GetHarvestedCropTypes(),
                lastRunResources = gm.LastRunResources,
                lastRunDuration = gm.LastRunDuration,
                bestRunRate = gm.BestRunRate,
            },
        };

        // ── Inventory ─────────────────────────────────────────
        foreach (ItemType item in Enum.GetValues(typeof(ItemType)))
        {
            float amt = inv.Get(item);
            if (amt > 0)
            {
                data.invKeys.Add((int)item);
                data.invVals.Add(amt);
            }
        }

        // ── Unlocks ───────────────────────────────────────────
        foreach (UnlockType type in Enum.GetValues(typeof(UnlockType)))
        {
            int lvl = ul.NumUnlocked(type);
            if (lvl > 0)
            {
                data.unlockKeys.Add((int)type);
                data.unlockVals.Add(lvl);
            }
        }

        // ── Grid ──────────────────────────────────────────────
        for (int x = 0; x < gr.WorldSize; x++)
        {
            for (int y = 0; y < gr.WorldSize; y++)
            {
                var tile = gr.GetTile(x, y);
                if (tile == null) continue;

                // Chỉ save tile nếu khác trạng thái mặc định
                bool nonDefaultGround = tile.GroundType != GroundType.Grassland;
                bool hasPlant = tile.HasPlant;
                bool hasWater = tile.WaterLevel > 0.01f;

                if (!nonDefaultGround && !hasPlant && !hasWater) continue;

                var ts = new TileSave
                {
                    x = x,
                    y = y,
                    groundType = (int)tile.GroundType,
                    entityType = hasPlant ? (int)tile.Plant.EntityType : -1,
                    elapsed = hasPlant ? tile.Plant.ElapsedTime : 0f,
                    waterLevel = tile.WaterLevel,
                };

                // Plant-specific extra data
                if (hasPlant)
                {
                    ts.fertilized = tile.Plant.IsFertilized;
                    switch (tile.Plant)
                    {
                        case CactusPlant cp: ts.extraInt = cp.Size; break;
                        case SunflowerPlant sp: ts.extraInt = sp.Petals; break;
                        case PumpkinPlant pp: ts.extraBool = pp.IsDead; break;
                        case GenericPlant gp:
                            ts.companionEntityType = (int)gp.CompanionEntity;
                            ts.companionX = gp.CompanionPosition.x;
                            ts.companionY = gp.CompanionPosition.y;
                            break;
                    }
                }

                data.tiles.Add(ts);
            }
        }

        return data;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Apply (data → game)

    private void ApplySaveData(GameSaveData data)
    {
        var gm = GameManager.Instance;
        var inv = gm.inventory;
        var ul = gm.unlocks;
        var gr = gm.gridManager;
        var dr = gm.drone;

        // ── Inventory ─────────────────────────────────────────
        // Reset về 0 trước
        inv.Initialize();
        for (int i = 0; i < data.invKeys.Count; i++)
            inv.Add((ItemType)data.invKeys[i], data.invVals[i]);

        // ── Unlocks ───────────────────────────────────────────
        // Phải restore trước grid vì grid/drone cần unlock state
        ul.Initialize();
        for (int i = 0; i < data.unlockKeys.Count; i++)
            ul.RestoreLevel((UnlockType)data.unlockKeys[i], data.unlockVals[i]);

        // ── Grid ──────────────────────────────────────────────
        // Resize nếu world lớn hơn default (3)
        if (data.worldSize != gr.WorldSize)
            gr.Resize(data.worldSize);
        else
            gr.Clear();  // reset tile về default trước khi load

        foreach (var ts in data.tiles)
        {
            var tile = gr.GetTile(ts.x, ts.y);
            if (tile == null) continue;

            tile.GroundType = (GroundType)ts.groundType;

            // Restore water
            if (ts.waterLevel > 0f)
                tile.AddWater(ts.waterLevel);

            // Restore plant
            if (ts.entityType >= 0)
            {
                var entity = (EntityType)ts.entityType;
                var plant = PlantFactory.Create(entity);
                if (plant != null)
                {
                    plant.SetPosition(ts.x, ts.y);
                    plant.ElapsedTime = ts.elapsed;

                    // Restore plant-specific data
                    switch (plant)
                    {
                        case CactusPlant cp: cp.RestoreSize(ts.extraInt); break;
                        case SunflowerPlant sp: sp.RestorePetals(ts.extraInt); break;
                        case PumpkinPlant pp: pp.RestoreDead(ts.extraBool); break;
                        case GenericPlant gp:
                            gp.RestoreCompanion((EntityType)ts.companionEntityType,
                                ts.companionX, ts.companionY, gr.WorldSize);
                            break;
                    }
                    plant.RestoreFertilized(ts.fertilized);

                    tile.Plant = plant;

                    // FIX: gan tile.Plant truc tiep o day khong tu tao
                    // hinh 3D nhu khi trong qua GridManager.PlantAt() - phai
                    // goi rieng de cay hien dung hinh sau khi load save.
                    gr.SpawnPlantVisualPublic(ts.x, ts.y, entity);
                }
            }
        }

        gr.RestoreSunflowerBonusSuppressed(data.sunflowerBonusSuppressed);

        // ── Maze overlay ──────────────────────────────────────
        // v1-v3 saves have no maze state. A saved active maze replaces the
        // normal farm board after tile restore, before drone positions load.
        if (gm.mazeManager != null)
            gm.mazeManager.RestoreMaze(data.maze);

        // ── Drones ────────────────────────────────────────────
        // v1/v2 saves do not have a drones list. Keep their legacy primary
        // coordinate as Drone #1 while v3 restores every worker in order.
        if (gm.droneManager != null)
        {
            List<DroneStateSave> droneStates = data.drones;
            if (droneStates == null || droneStates.Count == 0)
            {
                droneStates = new List<DroneStateSave>
                {
                    new DroneStateSave { x = data.droneX, y = data.droneY }
                };
            }
            gm.droneManager.RestoreDroneStates(droneStates);
        }
        else
        {
            dr.RestorePosition(new Vector2Int(data.droneX, data.droneY));
        }

        // ── Dinosaur Hat ─────────────────────────────────────
        // Restored after Drone positions because the Apple overlay and hat
        // visual belong to the primary Drone's final tile, not the default.
        if (gm.dinosaurManager != null)
            gm.dinosaurManager.RestoreDinosaur(data.dinosaur, dr);

        // Farm Stats comes last: it is derived from successful harvests, and
        // must not observe the inventory/unlock restore operations as output.
        FarmStatsSave stats = data.farmStats ?? new FarmStatsSave();
        gm.RestoreFarmStats(
            stats.totalHarvests,
            stats.totalResources,
            stats.harvestedCropTypes,
            stats.lastRunResources,
            stats.lastRunDuration,
            stats.bestRunRate);
    }

    #endregion
}

// ═══════════════════════════════════════════════════════════════
// Save data structs (phải [Serializable] cho JsonUtility)
// ═══════════════════════════════════════════════════════════════

[Serializable]
public class GameSaveData
{
    public int version;
    public string savedAt;

    // Inventory
    public List<int> invKeys = new List<int>();
    public List<float> invVals = new List<float>();

    // Unlocks
    public List<int> unlockKeys = new List<int>();
    public List<int> unlockVals = new List<int>();

    // World
    public int worldSize;
    public int droneX, droneY;
    // v3 worker positions. Null/empty means a legacy one-drone save.
    public List<DroneStateSave> drones;
    // v4 perfect-maze overlay. Null means normal farming mode.
    public MazeSave maze;
    // v9 Dinosaur Hat apple/tail state. Null means no hat is equipped.
    public DinosaurSave dinosaur;
    // v5 field state: false is a safe default for all older saves.
    public bool sunflowerBonusSuppressed;

    // Tiles (chỉ tile khác mặc định)
    public List<TileSave> tiles = new List<TileSave>();

    // Sandbox automation feedback. Missing from older JSON saves is safe:
    // JsonUtility leaves it null and ApplySaveData initializes zero stats.
    public FarmStatsSave farmStats;
}

[Serializable]
public class FarmStatsSave
{
    public int totalHarvests;
    public float totalResources;
    public List<int> harvestedCropTypes = new List<int>();
    public float lastRunResources;
    public float lastRunDuration;
    public float bestRunRate;
}

[Serializable]
public class DroneStateSave
{
    public int x;
    public int y;
}

[Serializable]
public class DinosaurSave
{
    public bool equipped;
    public bool hasApple;
    public int appleX, appleY;
    public int nextAppleX, nextAppleY;
    public List<DinosaurTailSave> tail = new List<DinosaurTailSave>();
}

[Serializable]
public class DinosaurTailSave
{
    public int x, y;
}

[Serializable]
public class TileSave
{
    public int x, y;
    public int groundType;   // GroundType enum cast to int
    public int entityType;   // EntityType enum cast to int, -1 = no plant
    public float elapsed;      // PlantBase._elapsed
    public float waterLevel;
    public int extraInt;     // CactusPlant.Size | SunflowerPlant.Petals
    public bool extraBool;    // PumpkinPlant.IsDead
    // v6 GenericPlant companion request. Old saves deserialize None (0),
    // which RestoreCompanion intentionally migrates to one random valid pair.
    public int companionEntityType;
    public int companionX, companionY;
    // v7: a fertilized crop converts half of its primary harvest to WeirdSubstance.
    // Missing fields on older saves safely remain false.
    public bool fertilized;
}

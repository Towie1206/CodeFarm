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

public class SaveSystem : MonoBehaviour
{
    // FIX: Sandbox mode dung save slot RIENG, tach biet hoan toan voi
    // save cua Level 1-6. Neu dung chung 1 key, nguoi choi nghich trong
    // Sandbox (xoa farm, test bua) se ghi de mat save that cua tien trinh
    // level. SaveKey tu dong doi theo ten scene dang active.
    private const string SAVE_KEY_MAIN = "CodeFarm_Save_v1";
    private const string SAVE_KEY_SANDBOX = "CodeFarm_Save_Sandbox_v1";

    private static string SAVE_KEY =>
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Sandbox"
            ? SAVE_KEY_SANDBOX
            : SAVE_KEY_MAIN;
    private const float AUTO_SAVE_INTERVAL = 60f;   // giây

    // Events để UI subscribe ("Saved!" "Loaded!")
    public Action<string> OnSaved;
    public Action<string> OnLoaded;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // Auto-save mỗi 60 giây
        InvokeRepeating(nameof(AutoSave), AUTO_SAVE_INTERVAL, AUTO_SAVE_INTERVAL);
    }

    private void OnApplicationQuit() => Save();
    private void AutoSave() => Save();

    // ─────────────────────────────────────────────────────────────
    #region Public API

    public bool HasSave() => PlayerPrefs.HasKey(SAVE_KEY);

    public void Save()
    {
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
        if (!HasSave())
        {
            Debug.Log("[Save] No save found – starting fresh.");
            return;
        }

        try
        {
            string json = PlayerPrefs.GetString(SAVE_KEY, "");
            if (string.IsNullOrEmpty(json)) return;

            var data = JsonUtility.FromJson<GameSaveData>(json);
            if (data == null) return;

            ApplySaveData(data);

            string msg = $"[Save] Loaded save from {data.savedAt}";
            Debug.Log(msg);
            OnLoaded?.Invoke(msg);
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] Load failed: " + e.Message);
        }
    }

    public void DeleteSave()
    {
        PlayerPrefs.DeleteKey(SAVE_KEY);
        PlayerPrefs.Save();
        Debug.Log("[Save] Save deleted.");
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
            version = 1,
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            worldSize = gr.WorldSize,
            droneX = dr.Position.x,
            droneY = dr.Position.y,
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
                    switch (tile.Plant)
                    {
                        case CactusPlant cp: ts.extraInt = cp.Size; break;
                        case SunflowerPlant sp: ts.extraInt = sp.Petals; break;
                        case PumpkinPlant pp: ts.extraBool = pp.IsDead; break;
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
                    }

                    tile.Plant = plant;

                    // FIX: gan tile.Plant truc tiep o day khong tu tao
                    // hinh 3D nhu khi trong qua GridManager.PlantAt() - phai
                    // goi rieng de cay hien dung hinh sau khi load save.
                    gr.SpawnPlantVisualPublic(ts.x, ts.y, entity);
                }
            }
        }

        // ── Drone ─────────────────────────────────────────────
        dr.RestorePosition(new Vector2Int(data.droneX, data.droneY));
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

    // Tiles (chỉ tile khác mặc định)
    public List<TileSave> tiles = new List<TileSave>();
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
}
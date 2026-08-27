// ═══════════════════════════════════════════════════════════════
// UnlockSystem.cs  –  Research tree
// CHANGES:
//   - Thêm Cactus vào CostTable
//   - OnUnlocked: kết nối Speed → Drone, Trees/Carrots → YieldLevel
// ═══════════════════════════════════════════════════════════════
using System.Collections.Generic;
using UnityEngine;

// ── 1 dòng trong bảng giá: unlock loại gì, ở level mấy, tốn bao nhiêu ────
public class UnlockCostEntry
{
    public UnlockType type;
    public int level;
    public List<ItemStack> cost;

    public UnlockCostEntry(UnlockType type, int level, List<ItemStack> cost)
    {
        this.type = type;
        this.level = level;
        this.cost = cost;
    }
}

public class UnlockSystem : MonoBehaviour
{
    /// <summary>Raised after a Research level has been purchased or restored and its effect applied.</summary>
    public event System.Action<UnlockType, int> OnUnlockChanged;

    // ── Data ─────────────────────────────────────────────────────
    private Dictionary<UnlockType, int> _levels = new Dictionary<UnlockType, int>();

    // ── Cost table ───────────────────────────────────────────────
    // Danh sách phẳng thay vì Dictionary theo cặp (type, level) - dễ đọc
    // và dễ thêm dòng mới hơn, chỉ cần dò tuần tự khi tìm giá (List nhỏ,
    // không ảnh hưởng performance).
    private static readonly List<UnlockCostEntry> CostTable = new List<UnlockCostEntry>
    {
        // Speed (6 levels; the final Bone tier is intentionally rare)
        new UnlockCostEntry(UnlockType.Speed, 1, new List<ItemStack>{ new ItemStack(ItemType.Hay,    20) }),
        new UnlockCostEntry(UnlockType.Speed, 2, new List<ItemStack>{ new ItemStack(ItemType.Hay,   100) }),
        new UnlockCostEntry(UnlockType.Speed, 3, new List<ItemStack>{ new ItemStack(ItemType.Wood,   50) }),
        new UnlockCostEntry(UnlockType.Speed, 4, new List<ItemStack>{ new ItemStack(ItemType.Carrot, 30) }),
        new UnlockCostEntry(UnlockType.Speed, 5, new List<ItemStack>{ new ItemStack(ItemType.Carrot,200) }),
        // Speed lv6 - dùng Bone (item hiếm mới, nguồn: đào quanh gốc Tree)
        new UnlockCostEntry(UnlockType.Speed, 6, new List<ItemStack>{ new ItemStack(ItemType.Bone, 3) }),

        // Plant
        new UnlockCostEntry(UnlockType.Plant, 1, new List<ItemStack>{ new ItemStack(ItemType.Hay, 10) }),

        // Costs: lets scripts inspect trade/seed/Research requirements with get_cost().
        new UnlockCostEntry(UnlockType.Costs, 1, new List<ItemStack>{ new ItemStack(ItemType.Carrot, 30) }),

        // Watering receives one 0.25-water tank every 10 seconds at level one;
        // each tier doubles delivery. Prices match the current reference tree.
        new UnlockCostEntry(UnlockType.Watering, 1, new List<ItemStack>{ new ItemStack(ItemType.Wood, 50) }),
        new UnlockCostEntry(UnlockType.Watering, 2, new List<ItemStack>{ new ItemStack(ItemType.Wood, 200) }),
        new UnlockCostEntry(UnlockType.Watering, 3, new List<ItemStack>{ new ItemStack(ItemType.Wood, 800) }),
        new UnlockCostEntry(UnlockType.Watering, 4, new List<ItemStack>{ new ItemStack(ItemType.Wood, 3200) }),
        new UnlockCostEntry(UnlockType.Watering, 5, new List<ItemStack>{ new ItemStack(ItemType.Wood, 12800) }),
        new UnlockCostEntry(UnlockType.Watering, 6, new List<ItemStack>{ new ItemStack(ItemType.Wood, 51200) }),
        new UnlockCostEntry(UnlockType.Watering, 7, new List<ItemStack>{ new ItemStack(ItemType.Wood, 205000) }),
        new UnlockCostEntry(UnlockType.Watering, 8, new List<ItemStack>{ new ItemStack(ItemType.Wood, 819000) }),
        new UnlockCostEntry(UnlockType.Watering, 9, new List<ItemStack>{ new ItemStack(ItemType.Wood, 3280000) }),

        // Fertilizer follows the same timed-delivery model and converts half
        // of a fertilized plant's primary harvest into WeirdSubstance.
        new UnlockCostEntry(UnlockType.Fertilizer, 1, new List<ItemStack>{ new ItemStack(ItemType.Wood, 500) }),
        new UnlockCostEntry(UnlockType.Fertilizer, 2, new List<ItemStack>{ new ItemStack(ItemType.Wood, 1500) }),
        new UnlockCostEntry(UnlockType.Fertilizer, 3, new List<ItemStack>{ new ItemStack(ItemType.Wood, 9000) }),
        new UnlockCostEntry(UnlockType.Fertilizer, 4, new List<ItemStack>{ new ItemStack(ItemType.Wood, 54000) }),

        // Expand (mở rộng map)
        new UnlockCostEntry(UnlockType.Expand, 1, new List<ItemStack>{ new ItemStack(ItemType.Hay,   20) }),
        new UnlockCostEntry(UnlockType.Expand, 2, new List<ItemStack>{ new ItemStack(ItemType.Wood,  20) }),
        new UnlockCostEntry(UnlockType.Expand, 3, new List<ItemStack>{ new ItemStack(ItemType.Wood, 100) }),
        new UnlockCostEntry(UnlockType.Expand, 4, new List<ItemStack>{ new ItemStack(ItemType.Carrot,50) }),
        // Expand lv5 - dùng Gold (item hiếm, nguồn: hoàn thành Maze)
        new UnlockCostEntry(UnlockType.Expand, 5, new List<ItemStack>{ new ItemStack(ItemType.Gold, 5) }),

        // Drones (Sandbox only): each tier adds one persistent worker slot.
        // The first worker is intentionally affordable from the early loop;
        // later workers require the advanced crop chain.
        new UnlockCostEntry(UnlockType.Drones, 1, new List<ItemStack>{ new ItemStack(ItemType.Wood, 50), new ItemStack(ItemType.Carrot, 50) }),
        new UnlockCostEntry(UnlockType.Drones, 2, new List<ItemStack>{ new ItemStack(ItemType.Carrot, 150), new ItemStack(ItemType.Pumpkin, 10) }),
        new UnlockCostEntry(UnlockType.Drones, 3, new List<ItemStack>{ new ItemStack(ItemType.DroneCore, 1), new ItemStack(ItemType.Gold, 5) }),

        // Mazes (Sandbox only): each tier doubles both treasure value and
        // WeirdSubstance needed per maze side. The late tiers follow the
        // reference's Cactus-based scaling.
        new UnlockCostEntry(UnlockType.Mazes, 1, new List<ItemStack>{ new ItemStack(ItemType.WeirdSubstance, 1000) }),
        new UnlockCostEntry(UnlockType.Mazes, 2, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 12000) }),
        new UnlockCostEntry(UnlockType.Mazes, 3, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 72000) }),
        new UnlockCostEntry(UnlockType.Mazes, 4, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 432000) }),
        new UnlockCostEntry(UnlockType.Mazes, 5, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 2590000) }),
        new UnlockCostEntry(UnlockType.Mazes, 6, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 15600000) }),

        // Dinosaur Hat: the same six-tier Cactus progression as the current
        // reference tree. The hat consumes Pumpkins for Apples and converts a
        // completed tail into quadratic Bone output.
        new UnlockCostEntry(UnlockType.Dinosaurs, 1, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 2000) }),
        new UnlockCostEntry(UnlockType.Dinosaurs, 2, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 12000) }),
        new UnlockCostEntry(UnlockType.Dinosaurs, 3, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 72000) }),
        new UnlockCostEntry(UnlockType.Dinosaurs, 4, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 432000) }),
        new UnlockCostEntry(UnlockType.Dinosaurs, 5, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 2590000) }),
        new UnlockCostEntry(UnlockType.Dinosaurs, 6, new List<ItemStack>{ new ItemStack(ItemType.Cactus, 15600000) }),

        // Polyculture is always capable of a lucky 5x hit. These documented
        // first two tiers reveal get_companion() and raise it to 10x then 20x.
        new UnlockCostEntry(UnlockType.Polyculture, 1, new List<ItemStack>{ new ItemStack(ItemType.Pumpkin, 3000) }),
        new UnlockCostEntry(UnlockType.Polyculture, 2, new List<ItemStack>{ new ItemStack(ItemType.Bone, 10000) }),

        // Trees (lv1 = yield tăng, lv2 = yield tăng thêm)
        new UnlockCostEntry(UnlockType.Trees, 1, new List<ItemStack>{ new ItemStack(ItemType.Hay,  15) }),
        new UnlockCostEntry(UnlockType.Trees, 2, new List<ItemStack>{ new ItemStack(ItemType.Wood, 30) }),
        // Trees lv3 - dùng WeirdSubstance cho tuyến tiến trình Maze nâng cao.
        new UnlockCostEntry(UnlockType.Trees, 3, new List<ItemStack>{ new ItemStack(ItemType.WeirdSubstance, 4) }),

        // Carrots (lv1 = mở khóa trồng, lv2 = yield tăng)
        new UnlockCostEntry(UnlockType.Carrots, 1, new List<ItemStack>{ new ItemStack(ItemType.Hay, 30), new ItemStack(ItemType.Wood, 15) }),
        new UnlockCostEntry(UnlockType.Carrots, 2, new List<ItemStack>{ new ItemStack(ItemType.Carrot, 50) }),

        // Sunflowers
        // Curriculum: Bài 4 kết thúc ở mốc 40 Carrot. Research dùng một nửa
        // và chừa 20 Carrot làm seed reserve để người chơi có thể lập field
        // Sunflower ngay, thay vì tiêu sạch seed rồi kẹt trong vòng lặp farm lại.
        new UnlockCostEntry(UnlockType.Sunflowers, 1, new List<ItemStack>{ new ItemStack(ItemType.Carrot, 20) }),

        // Pumpkins
        // Bài 5 cần mở Pumpkin trước, sau đó tự tạo Pumpkin trong farm để
        // mở Cactus. Giữ chi phí khởi động nhỏ để trọng tâm vẫn là code.
        new UnlockCostEntry(UnlockType.Pumpkins, 1, new List<ItemStack>{ new ItemStack(ItemType.Carrot, 1) }),

        // Cactus (FIX: đã có trong enum nhưng thiếu cost → không unlock được)
        new UnlockCostEntry(UnlockType.Cactus, 1, new List<ItemStack>{ new ItemStack(ItemType.Pumpkin, 1), new ItemStack(ItemType.Carrot, 1) }),
    };

    // ── Init ─────────────────────────────────────────────────────
    public void Initialize()
    {
        foreach (UnlockType t in System.Enum.GetValues(typeof(UnlockType)))
            _levels[t] = 0;
    }

    // ── Query ────────────────────────────────────────────────────
    public int NumUnlocked(UnlockType type)
    {
        int level;
        if (_levels.TryGetValue(type, out level)) return level;
        return 0;
    }

    public bool IsUnlocked(UnlockType type) => NumUnlocked(type) > 0;

    /// <summary>
    /// Returns whether an enum slot maps to a live Research feature players
    /// may buy from the panel or from a script. Enum-only legacy slots remain
    /// intentionally unavailable because save data serializes their ordinals.
    /// </summary>
    public static bool IsResearchAvailable(UnlockType type)
    {
        switch (type)
        {
            case UnlockType.Speed:
            case UnlockType.Expand:
            case UnlockType.Trees:
            case UnlockType.Carrots:
            case UnlockType.Sunflowers:
            case UnlockType.Watering:
            case UnlockType.Fertilizer:
            case UnlockType.Pumpkins:
            case UnlockType.Cactus:
            case UnlockType.Polyculture:
            case UnlockType.Costs:
            case UnlockType.Drones:
            case UnlockType.Mazes:
            case UnlockType.Dinosaurs:
                return true;
            default:
                return false;
        }
    }

    public List<ItemStack> GetCost(UnlockType type, int targetLevel = -1)
    {
        int lvl = targetLevel;
        if (lvl == -1)
            lvl = NumUnlocked(type) + 1;

        foreach (UnlockCostEntry entry in CostTable)
        {
            if (entry.type == type && entry.level == lvl)
                return entry.cost;
        }
        return null; // không tìm thấy -> đã max level (hoặc chưa định nghĩa)
    }

    // ── Restore (dùng bởi SaveSystem – không tốn resources) ─────
    public void RestoreLevel(UnlockType type, int level)
    {
        if (level <= 0) return;
        _levels[type] = level;
        OnUnlocked(type, level); // re-apply side effects
        // UI can start before SaveSystem has restored Research. Notify it here
        // as well as on a live purchase so displays never keep a stale locked
        // command list after loading an existing farm.
        OnUnlockChanged?.Invoke(type, level);
    }

    // ── Unlock ───────────────────────────────────────────────────
    /// <summary>
    /// Attempts to buy the next level of a live Research feature and returns
    /// whether resources were spent and its effect was applied.
    /// </summary>
    public bool TryUnlock(UnlockType type)
    {
        if (!IsResearchAvailable(type)) return false;

        GameManager manager = GameManager.Instance;
        if (manager == null || manager.inventory == null) return false;
        if ((type == UnlockType.Drones || type == UnlockType.Mazes) &&
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Sandbox")
            return false;
        if (type == UnlockType.Expand &&
            (manager.GetWorldSize() >= manager.maxWorldSize ||
             (manager.mazeManager != null && manager.mazeManager.IsActive)))
            return false;

        int nextLevel = NumUnlocked(type) + 1;
        List<ItemStack> cost = GetCost(type, nextLevel);

        if (cost == null) return false; // maxed
        if (!GameManager.Instance.inventory.HasEnough(cost)) return false; // thiếu tiền

        manager.inventory.SpendAll(cost);
        _levels[type] = nextLevel;

        OnUnlocked(type, nextLevel);
        OnUnlockChanged?.Invoke(type, nextLevel);
        SoundManager.Instance.PlayUnlock();
        Debug.Log($"[Unlock] {type} → level {nextLevel}");
        return true;
    }

    // ── Side effects khi unlock ──────────────────────────────────
    // FIX: kết nối tất cả side effects thay vì chỉ Expand
    private void OnUnlocked(UnlockType type, int level)
    {
        switch (type)
        {
            // Speed: tăng tốc drone mỗi lần unlock
            case UnlockType.Speed:
                if (GameManager.Instance.droneManager != null)
                    GameManager.Instance.droneManager.ApplySpeedUpgrade(level);
                else
                    GameManager.Instance.drone.ApplySpeedUpgrade(level);
                break;

            // Expand: mở rộng world
            case UnlockType.Expand:
                GameManager.Instance.ExpandWorld();
                break;

            // Trees lv1 → YieldLevel 2, lv2 → YieldLevel 3
            case UnlockType.Trees:
                CropCatalog.Get(EntityType.Tree).YieldLevel = level + 1;
                Debug.Log($"[Unlock] Tree yield → {CropCatalog.Get(EntityType.Tree).YieldLevel}x");
                break;

            // Carrots lv2 → tăng yield (lv1 chỉ mở khóa, Drone.DoPlant kiểm tra)
            case UnlockType.Carrots:
                if (level >= 2)
                {
                    CropCatalog.Get(EntityType.Carrot).YieldLevel = level;
                    Debug.Log($"[Unlock] Carrot yield → {CropCatalog.Get(EntityType.Carrot).YieldLevel}x");
                }
                break;

            // Sunflowers, Pumpkins, Cactus: chỉ cần IsUnlocked() = true
            // Drone.DoPlant sẽ tự check, không cần side effect thêm
            case UnlockType.Sunflowers:
            case UnlockType.Pumpkins:
            case UnlockType.Cactus:
                Debug.Log($"[Unlock] {type} plant unlocked!");
                break;

            case UnlockType.Polyculture:
                Debug.Log($"[Unlock] Polyculture {5 * Mathf.Pow(2, level)}x. Use get_companion() to reveal plant requests.");
                break;

            case UnlockType.Watering:
            case UnlockType.Fertilizer:
                Debug.Log($"[Unlock] {type} supplies {Mathf.Pow(2, level - 1):0} tank(s) per 10 seconds.");
                break;

            case UnlockType.Costs:
                Debug.Log("[Unlock] Costs unlocked. Use get_cost() to inspect trade, seed, and Research costs.");
                break;

            case UnlockType.Mazes:
                Debug.Log("[Unlock] Mazes unlocked. Use WeirdSubstance on a mature Bush.");
                break;

            case UnlockType.Dinosaurs:
                Debug.Log("[Unlock] Dinosaurs unlocked. Use change_hat(Hats.DinosaurHat).");
                break;

            // Drones controls capacity. Physical workers materialize only
            // when a script explicitly assigns a function with spawn_drone().
            case UnlockType.Drones:
                Debug.Log($"[Unlock] Drone capacity -> {level + 1}");
                break;
        }
    }
}

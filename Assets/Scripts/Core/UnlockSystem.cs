// ═══════════════════════════════════════════════════════════════
// UnlockSystem.cs  –  Research tree
// CHANGES:
//   - Thêm Cactus vào CostTable
//   - OnUnlocked: kết nối Speed → Drone, Trees/Carrots → YieldLevel
// ═══════════════════════════════════════════════════════════════
using System.Collections.Generic;
using UnityEngine;

public class UnlockSystem : MonoBehaviour
{
    // ── Data ─────────────────────────────────────────────────────
    private Dictionary<UnlockType, int> _levels = new();

    // ── Cost table ───────────────────────────────────────────────
    private static readonly Dictionary<(UnlockType, int), List<ItemStack>> CostTable
        = new Dictionary<(UnlockType, int), List<ItemStack>>
    {
        // Speed (5 levels)
        { (UnlockType.Speed, 1), new List<ItemStack>{ new(ItemType.Hay,    20) } },
        { (UnlockType.Speed, 2), new List<ItemStack>{ new(ItemType.Hay,   100) } },
        { (UnlockType.Speed, 3), new List<ItemStack>{ new(ItemType.Wood,   50) } },
        { (UnlockType.Speed, 4), new List<ItemStack>{ new(ItemType.Carrot, 30) } },
        { (UnlockType.Speed, 5), new List<ItemStack>{ new(ItemType.Carrot,200) } },
        // Speed lv6 - dùng Bone (item hiếm mới, nguồn: đào quanh gốc Tree)
        { (UnlockType.Speed, 6), new List<ItemStack>{ new(ItemType.Bone, 3) } },

        // Plant
        { (UnlockType.Plant, 1), new List<ItemStack>{ new(ItemType.Hay,   10) } },

        // Expand (mở rộng map)
        { (UnlockType.Expand, 1), new List<ItemStack>{ new(ItemType.Hay,   20) } },
        { (UnlockType.Expand, 2), new List<ItemStack>{ new(ItemType.Wood,  20) } },
        { (UnlockType.Expand, 3), new List<ItemStack>{ new(ItemType.Wood, 100) } },
        { (UnlockType.Expand, 4), new List<ItemStack>{ new(ItemType.Carrot,50) } },
        // Expand lv5 - dùng Gold (item hiếm mới, nguồn: thu hoạch Cactus)
        { (UnlockType.Expand, 5), new List<ItemStack>{ new(ItemType.Gold, 5) } },

        // Trees (lv1 = yield tăng, lv2 = yield tăng thêm)
        { (UnlockType.Trees, 1), new List<ItemStack>{ new(ItemType.Hay,  15) } },
        { (UnlockType.Trees, 2), new List<ItemStack>{ new(ItemType.Wood, 30) } },
        // Trees lv3 - dùng WeirdSubstance (item hiếm mới, nguồn: thu hoạch Sunflower)
        { (UnlockType.Trees, 3), new List<ItemStack>{ new(ItemType.WeirdSubstance, 4) } },

        // Carrots (lv1 = mở khóa trồng, lv2 = yield tăng)
        { (UnlockType.Carrots, 1), new List<ItemStack>{ new(ItemType.Hay, 30), new(ItemType.Wood, 15) } },
        { (UnlockType.Carrots, 2), new List<ItemStack>{ new(ItemType.Carrot, 50) } },

        // Sunflowers
        { (UnlockType.Sunflowers, 1), new List<ItemStack>{ new(ItemType.Carrot, 100) } },

        // Pumpkins
        { (UnlockType.Pumpkins, 1), new List<ItemStack>{ new(ItemType.Carrot, 200) } },

        // Cactus (FIX: đã có trong enum nhưng thiếu cost → không unlock được)
        { (UnlockType.Cactus, 1), new List<ItemStack>{ new(ItemType.Pumpkin, 5), new(ItemType.Carrot, 100) } },

        // Scripting
        { (UnlockType.Loops,     1), new List<ItemStack>{ new(ItemType.Hay,  50) } },
        { (UnlockType.Variables, 1), new List<ItemStack>{ new(ItemType.Wood, 20) } },
    };

    // ── Init ─────────────────────────────────────────────────────
    public void Initialize()
    {
        foreach (UnlockType t in System.Enum.GetValues(typeof(UnlockType)))
            _levels[t] = 0;
    }

    // ── Query ────────────────────────────────────────────────────
    public int NumUnlocked(UnlockType type) => _levels.TryGetValue(type, out int v) ? v : 0;
    public bool IsUnlocked(UnlockType type) => NumUnlocked(type) > 0;

    public List<ItemStack> GetCost(UnlockType type, int targetLevel = -1)
    {
        int lvl = targetLevel == -1 ? NumUnlocked(type) + 1 : targetLevel;
        return CostTable.TryGetValue((type, lvl), out var cost) ? cost : null;
    }

    // ── Restore (dùng bởi SaveSystem – không tốn resources) ─────
    public void RestoreLevel(UnlockType type, int level)
    {
        if (level <= 0) return;
        _levels[type] = level;
        OnUnlocked(type, level); // re-apply side effects
    }

    // ── Unlock ───────────────────────────────────────────────────
    public bool TryUnlock(UnlockType type)
    {
        int nextLevel = NumUnlocked(type) + 1;
        var cost = GetCost(type, nextLevel);

        if (cost == null) return false; // maxed
        if (!GameManager.Instance.inventory.HasEnough(cost)) return false; // thiếu tiền

        GameManager.Instance.inventory.SpendAll(cost);
        _levels[type] = nextLevel;

        OnUnlocked(type, nextLevel);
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
                GameManager.Instance.drone.ApplySpeedUpgrade(level);
                break;

            // Expand: mở rộng world
            case UnlockType.Expand:
                GameManager.Instance.ExpandWorld();
                break;

            // Trees lv1 → YieldLevel 2, lv2 → YieldLevel 3
            case UnlockType.Trees:
                TreePlant.YieldLevel = level + 1;
                Debug.Log($"[Unlock] Tree yield → {TreePlant.YieldLevel}x");
                break;

            // Carrots lv2 → tăng yield (lv1 chỉ mở khóa, Drone.DoPlant kiểm tra)
            case UnlockType.Carrots:
                if (level >= 2)
                {
                    CarrotPlant.YieldLevel = level;
                    Debug.Log($"[Unlock] Carrot yield → {CarrotPlant.YieldLevel}x");
                }
                break;

            // Sunflowers, Pumpkins, Cactus: chỉ cần IsUnlocked() = true
            // Drone.DoPlant sẽ tự check, không cần side effect thêm
            case UnlockType.Sunflowers:
            case UnlockType.Pumpkins:
            case UnlockType.Cactus:
                Debug.Log($"[Unlock] {type} plant unlocked!");
                break;

            // Scripting unlocks: ScriptInterpreter có thể check IsUnlocked()
            case UnlockType.Loops:
            case UnlockType.Variables:
                Debug.Log($"[Unlock] {type} scripting feature unlocked!");
                break;
        }
    }
}
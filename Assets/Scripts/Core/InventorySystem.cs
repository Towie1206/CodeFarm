// ═══════════════════════════════════════════════════════════════
// InventorySystem.cs  –  Quản lý tất cả items của player
// ═══════════════════════════════════════════════════════════════
using System;
using System.Collections.Generic;
using UnityEngine;

public class InventorySystem : MonoBehaviour
{
    // ── Data ─────────────────────────────────────────────────────
    private Dictionary<ItemType, float> _items = new Dictionary<ItemType, float>();

    // ── Events ───────────────────────────────────────────────────
    /// <summary>Bắn ra khi bất kỳ item nào thay đổi</summary>
    public Action<ItemType, float> OnItemChanged;

    // ── Init ─────────────────────────────────────────────────────
    public void Initialize()
    {
        foreach (ItemType t in Enum.GetValues(typeof(ItemType)))
            _items[t] = 0f;
    }

    // ── Read ─────────────────────────────────────────────────────
    public float Get(ItemType item)
    {
        float amount;
        if (_items.TryGetValue(item, out amount)) return amount;
        return 0f;
    }

    public bool HasEnough(ItemType item, float amount)
        => Get(item) >= amount;

    public bool HasEnough(List<ItemStack> costs)
    {
        foreach (ItemStack c in costs)
            if (!HasEnough(c.item, c.amount)) return false;
        return true;
    }

    // ── Write ────────────────────────────────────────────────────
    public void Add(ItemType item, float amount)
    {
        _items[item] = Get(item) + amount;
        OnItemChanged?.Invoke(item, _items[item]);
    }

    public bool Spend(ItemType item, float amount)
    {
        if (!HasEnough(item, amount)) return false;
        _items[item] -= amount;
        OnItemChanged?.Invoke(item, _items[item]);
        return true;
    }

    public bool SpendAll(List<ItemStack> costs)
    {
        if (!HasEnough(costs)) return false;
        foreach (ItemStack c in costs) Spend(c.item, c.amount);
        return true;
    }
}

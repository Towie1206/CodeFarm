// ═══════════════════════════════════════════════════════════════
// GameTypes.cs  –  Tất cả enum & kiểu dữ liệu dùng chung
// ═══════════════════════════════════════════════════════════════
using System.Collections.Generic;
using UnityEngine;

// ── Items ──────────────────────────────────────────────────────
public enum ItemType
{
    Hay, Wood, Carrot, Pumpkin, Gold,
    Water, Fertilizer, Power, Cactus, Bone,
    WeirdSubstance
}

// ── Entities (plant types) ─────────────────────────────────────
public enum EntityType
{
    None,
    Grass, Bush, Tree,
    Carrot, Pumpkin, Sunflower,
    Cactus, Hedge, Treasure,
    DeadPumpkin
}

// ── Ground ────────────────────────────────────────────────────
public enum GroundType
{
    Grassland,
    Soil
}

// ── Movement ──────────────────────────────────────────────────
public enum Direction
{
    North, South, East, West
}

// ── Unlock/Research tree ──────────────────────────────────────
public enum UnlockType
{
    None,
    Speed, Plant, Expand,
    Loops, Variables, Operators, Functions,
    Lists, Dictionaries, Senses,
    Carrots, Trees, Grass, Sunflowers,
    Watering, Fertilizer, Pumpkins,
    Mazes, Cactus, Megafarm, Dinosaurs,
    Polyculture, Costs, Debug, Import,
    Utilities, Hats, AutoUnlock,
    Leaderboard, Simulation, Timing
}

// ── Data containers ───────────────────────────────────────────
[System.Serializable]
public class ItemStack
{
    public ItemType item;
    public float amount;

    public ItemStack(ItemType item, float amount)
    {
        this.item   = item;
        this.amount = amount;
    }
}

[System.Serializable]
public class UnlockRequirement
{
    public UnlockType type;
    public int        maxLevel;
    public List<ItemStack> costPerLevel = new List<ItemStack>();
}

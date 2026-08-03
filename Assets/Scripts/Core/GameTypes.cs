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
    WeirdSubstance,
    // Append-only: Inventory save data stores enum ordinals. DroneCore is a
    // terminal Cactus-sorting contract item used for the final Worker slot.
    DroneCore
}

// ── Entities (plant types) ─────────────────────────────────────
public enum EntityType
{
    None,
    Grass, Bush, Tree,
    Carrot, Pumpkin, Sunflower,
    Cactus, Hedge, Treasure,
    DeadPumpkin,
    // Append-only: saved tiles serialize enum ordinals. Apples are a
    // Dinosaur Hat overlay, not a plant that occupies a GridTile.
    Apple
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

// ── Cosmetic/tool hats ──────────────────────────────────────────
// Kept separate from EntityType: a hat belongs to a Drone, never a tile.
public enum HatType
{
    None,
    DinosaurHat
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
    Leaderboard, Simulation, Timing,
    // Append-only: save data stores enum ordinals. This adds one Sandbox-only
    // research path without changing any legacy or campaign ordinal.
    Drones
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

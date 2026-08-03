// TradeSystem.cs - owns the small, intentional output contract that turns a
// solved Cactus field into the final Worker prerequisite. Inventory is
// already persisted by SaveSystem, so no separate market state is required.
using System.Collections.Generic;
using UnityEngine;

public class TradeSystem : MonoBehaviour
{
    private class TradeOffer
    {
        public ItemType item;
        public List<ItemStack> cost;

        public TradeOffer(ItemType item, List<ItemStack> cost)
        {
            this.item = item;
            this.cost = cost;
        }
    }

    // Do not turn this into a general seed marketplace: CodeFarm already
    // correctly pays seed costs directly in plant(). This one contract gives
    // Cactus sorting a strategic terminal without creating an arbitrage path.
    private static readonly List<TradeOffer> Offers = new List<TradeOffer>
    {
        new TradeOffer(ItemType.DroneCore, new List<ItemStack>
        {
            new ItemStack(ItemType.Cactus, 50)
        }),
    };

    /// <summary>Returns a defensive copy so callers can never mutate prices.</summary>
    public List<ItemStack> GetTradeCost(ItemType item)
    {
        foreach (TradeOffer offer in Offers)
        {
            if (offer.item != item) continue;
            return CopyCost(offer.cost);
        }
        return null;
    }

    /// <summary>
    /// Trades exactly one item. `trade()` intentionally has no bulk mode so
    /// an automation script must make its exchange cadence explicit.
    /// </summary>
    public bool TryTrade(ItemType item)
    {
        // Trades are a post-curriculum Sandbox contract. Edit-mode smoke
        // tests remain allowed so their pure model invariants can run.
        if (Application.isPlaying && UnityEngine.SceneManagement.SceneManager
            .GetActiveScene().name != "Sandbox")
            return false;

        InventorySystem inventory = GameManager.Instance != null
            ? GameManager.Instance.inventory
            : null;
        List<ItemStack> cost = GetTradeCost(item);
        if (inventory == null || cost == null || !inventory.HasEnough(cost)) return false;

        inventory.SpendAll(cost);
        inventory.Add(item, 1);
        return true;
    }

    /// <summary>
    /// Returns a current script-visible cost for an item trade, a plant seed,
    /// or a Research level. `null` means the target has no available cost.
    /// </summary>
    public List<ItemStack> GetCost(object target, int targetLevel = -1)
    {
        if (target is ItemType item)
            return GetTradeCost(item);

        if (target is EntityType entity)
        {
            PlantBase plant = PlantFactory.Create(entity);
            return plant != null ? CopyCost(plant.GetCost()) : null;
        }

        if (target is UnlockType unlock)
        {
            UnlockSystem unlocks = GameManager.Instance != null
                ? GameManager.Instance.unlocks
                : null;
            return unlocks != null ? CopyCost(unlocks.GetCost(unlock, targetLevel)) : null;
        }

        return null;
    }

    private static List<ItemStack> CopyCost(List<ItemStack> source)
    {
        if (source == null) return null;
        var copy = new List<ItemStack>(source.Count);
        foreach (ItemStack item in source)
            copy.Add(new ItemStack(item.item, item.amount));
        return copy;
    }
}

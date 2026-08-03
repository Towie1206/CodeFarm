// PlantBase.cs  –  Abstract base cho tất cả cây trồng
using System.Collections.Generic;
using UnityEngine;

public abstract class PlantBase
{
    public abstract EntityType EntityType { get; }

    public int X { get; protected set; }
    public int Y { get; protected set; }
    public void SetPosition(int x, int y) { X = x; Y = y; }

    protected float _elapsed = 0f;
    public abstract float MaxGrowTime { get; }

    public float GrowProgress => Mathf.Clamp01(_elapsed / MaxGrowTime);
    public bool IsFullyGrown => _elapsed >= MaxGrowTime;
    public virtual bool CanHarvest => IsFullyGrown;

    /// <summary>Dùng bởi SaveSystem để serialize/restore trạng thái cây.</summary>
    public float ElapsedTime
    {
        get => _elapsed;
        set => _elapsed = Mathf.Clamp(value, 0f, MaxGrowTime * 2f);
    }

    private bool _firstGrowFired = false;
    private bool _isFertilized;
    public bool IsFertilized => _isFertilized;

    public virtual void Grow(float dt, float waterLevel)
    {
        if (IsFullyGrown) return;
        // Water affects every ground type. A full tile grows at the current
        // reference rate of five times normal speed.
        float mult = 1f + waterLevel * 4f;
        _elapsed += dt * mult;

        // hook – gọi đúng 1 lần khi cây mới fully grown
        if (IsFullyGrown && !_firstGrowFired)
        {
            _firstGrowFired = true;
            OnFirstFullyGrown();
        }
    }

    /// <summary>Override trong subclass nếu cần side-effect khi cây vừa trưởng thành</summary>
    protected virtual void OnFirstFullyGrown() { }

    /// <summary>
    /// Fertilizer instantly advances base growth time using the current water
    /// multiplier. It intentionally does not dry the ground, and marks the
    /// crop so half of its primary harvest becomes WeirdSubstance.
    /// </summary>
    public virtual void ApplyFertilizer(float baseSeconds, float waterLevel)
    {
        bool wasFullyGrown = IsFullyGrown;
        float multiplier = 1f + Mathf.Clamp01(waterLevel) * 4f;
        _elapsed = Mathf.Min(_elapsed + baseSeconds * multiplier, MaxGrowTime);
        _isFertilized = true;

        if (!wasFullyGrown && IsFullyGrown && !_firstGrowFired)
        {
            _firstGrowFired = true;
            OnFirstFullyGrown();
        }
    }

    /// <summary>Used by SaveSystem to restore the v7 fertilizer conversion flag.</summary>
    public void RestoreFertilized(bool fertilized) => _isFertilized = fertilized;

    public abstract bool CanGrowOn(GroundType ground);
    public abstract List<ItemStack> GetCost();
    public abstract List<ItemStack> Harvest();
}

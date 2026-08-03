// Plants.cs  –  Tất cả cây + PlantFactory
// v2 - THÊM: bonus drop ngẫu nhiên cho các item trước đây "chết" (không
// có nguồn thu thập nào): Water, Fertilizer, và Bone. Các cây có cơ chế
// đặc thù (Sunflower/Pumpkin/Cactus) tự quyết định harvest của chúng.
// Pumpkin is the square-farm crop. Dead plants intentionally block a mega
// pumpkin until the script replants that tile; GridManager permits that
// targeted replacement without clearing the entire farm.
using System.Collections.Generic;
using UnityEngine;

// ── Generic (crop không có cơ chế đặc thù - Grass/Bush/Tree/Carrot) ──
// Đọc toàn bộ hành vi từ CropDefinition (CropDefinition.cs) thay vì mỗi
// loại 1 class riêng - thêm crop mới không có cơ chế đặc thù chỉ cần
// thêm 1 entry vào CropCatalog, không cần file C# mới.
public class GenericPlant : PlantBase
{
    private static readonly EntityType[] CompanionTypes =
    {
        EntityType.Grass, EntityType.Bush, EntityType.Tree, EntityType.Carrot
    };

    private readonly CropDefinition _def;

    // Every ordinary crop keeps its own fixed companion request. The request
    // belongs to the plant rather than the tile, so it survives a save/load
    // and remains meaningful if future mechanics move the plant.
    public EntityType CompanionEntity { get; private set; } = EntityType.None;
    public Vector2Int CompanionPosition { get; private set; }
    public bool HasCompanionPreference => CompanionEntity != EntityType.None;

    public GenericPlant(CropDefinition def) => _def = def;

    public override EntityType EntityType => _def.Type;
    public override float MaxGrowTime => _def.MaxGrowTime;

    public override bool CanGrowOn(GroundType g)
        => _def.RequiredGround == null || _def.RequiredGround.Value == g;

    public override List<ItemStack> GetCost() => _def.Cost;

    public override List<ItemStack> Harvest()
    {
        List<ItemStack> drops = new List<ItemStack>
        {
            new ItemStack(_def.YieldItem, _def.BaseYieldAmount * _def.YieldLevel)
        };
        if (_def.BonusDropItem.HasValue && Random.value < _def.BonusDropChance)
            drops.Add(new ItemStack(_def.BonusDropItem.Value, 1));
        return drops;
    }

    /// <summary>
    /// Assigns a random requested crop and a valid position within three
    /// cardinal moves. The source crop itself is never a valid companion.
    /// </summary>
    public void ConfigureCompanion(int worldSize)
    {
        if (!SupportsPolyculture() || worldSize <= 1)
        {
            CompanionEntity = EntityType.None;
            return;
        }

        var positionSet = new HashSet<Vector2Int>();
        for (int dx = -3; dx <= 3; dx++)
        {
            for (int dy = -3; dy <= 3; dy++)
            {
                int distance = Mathf.Abs(dx) + Mathf.Abs(dy);
                if (distance == 0 || distance > 3)
                    continue;

                // Drone movement wraps at the farm boundary, so a companion
                // reachable in three moves across that boundary is valid too.
                Vector2Int target = new Vector2Int(
                    WrapCoordinate(X + dx, worldSize),
                    WrapCoordinate(Y + dy, worldSize));
                if (target.x == X && target.y == Y) continue;
                positionSet.Add(target);
            }
        }

        if (positionSet.Count == 0)
        {
            CompanionEntity = EntityType.None;
            return;
        }

        var positions = new List<Vector2Int>(positionSet);

        var types = new List<EntityType>(CompanionTypes.Length - 1);
        foreach (EntityType type in CompanionTypes)
            if (type != EntityType) types.Add(type);

        CompanionEntity = types[Random.Range(0, types.Count)];
        CompanionPosition = positions[Random.Range(0, positions.Count)];
    }

    /// <summary>Restores a persisted request or creates a safe v1-v5 migration.</summary>
    public void RestoreCompanion(EntityType entity, int x, int y, int worldSize)
    {
        int deltaX = Mathf.Abs(x - X);
        int deltaY = Mathf.Abs(y - Y);
        int distance = Mathf.Min(deltaX, worldSize - deltaX) +
            Mathf.Min(deltaY, worldSize - deltaY);
        bool validType = entity != EntityType &&
            (entity == EntityType.Grass || entity == EntityType.Bush ||
             entity == EntityType.Tree || entity == EntityType.Carrot);
        bool validPosition = x >= 0 && x < worldSize && y >= 0 && y < worldSize &&
            distance >= 1 && distance <= 3;

        if (SupportsPolyculture() && validType && validPosition)
        {
            CompanionEntity = entity;
            CompanionPosition = new Vector2Int(x, y);
        }
        else
        {
            ConfigureCompanion(worldSize);
        }
    }

    private bool SupportsPolyculture()
        => EntityType == EntityType.Grass || EntityType == EntityType.Bush ||
           EntityType == EntityType.Tree || EntityType == EntityType.Carrot;

    private static int WrapCoordinate(int value, int size)
    {
        int wrapped = value % size;
        return wrapped < 0 ? wrapped + size : wrapped;
    }
}

// ── Sunflower ──────────────────────────────────────────────────
public class SunflowerPlant : PlantBase
{
    // Petal count is a fixed, visible field-ranking value from planting.
    // It is measurable before maturity, so scripts can plan the harvest order.
    public int Petals { get; private set; }

    private static CropDefinition Def => CropCatalog.Get(EntityType.Sunflower);

    public override EntityType EntityType => EntityType.Sunflower;
    public override float MaxGrowTime => Def.MaxGrowTime;

    public SunflowerPlant() => Petals = Random.Range(7, 16);

    public override bool CanGrowOn(GroundType g)
        => Def.RequiredGround == null || Def.RequiredGround.Value == g;
    public override List<ItemStack> GetCost() => Def.Cost;
    public override List<ItemStack> Harvest()
    {
        // GridManager owns the farm-wide 10+ Sunflower / largest-Petal
        // calculation. Keep a safe single-Power fallback for direct callers.
        return new List<ItemStack> { new ItemStack(ItemType.Power, 1) };
    }

    /// <summary>Dùng bởi SaveSystem khi restore.</summary>
    public void RestorePetals(int p) => Petals = Mathf.Clamp(p, 7, 15);
}

// ── Pumpkin ────────────────────────────────────────────────────
// BUG FIX: đã xóa protected override OnFirstFullyGrown (không có trong base)
// thay bằng override Grow() trực tiếp
public class PumpkinPlant : PlantBase
{
    public static int YieldLevel = 1;
    public bool IsDead { get; private set; }
    private static CropDefinition Def => CropCatalog.Get(EntityType.Pumpkin);

    public override EntityType EntityType => EntityType.Pumpkin;
    public override float MaxGrowTime => Def.MaxGrowTime;

    // A dead Pumpkin is a failed square-farm tile, not an alternative
    // Fertilizer crop. It cannot be harvested; plant(Pumpkin) replaces it.
    public override bool CanHarvest => IsFullyGrown && !IsDead;

    private bool _deathChecked = false;

    public override void Grow(float dt, float waterLevel)
    {
        bool wasGrown = IsFullyGrown;
        base.Grow(dt, waterLevel);
        // Kiểm tra chết đúng 1 lần khi vừa fully grown
        if (!wasGrown && IsFullyGrown && !_deathChecked)
        {
            _deathChecked = true;
            IsDead = Random.value < 0.2f;
        }
    }

    public override void ApplyFertilizer(float baseSeconds, float waterLevel)
    {
        bool wasGrown = IsFullyGrown;
        base.ApplyFertilizer(baseSeconds, waterLevel);
        if (!wasGrown && IsFullyGrown && !_deathChecked)
        {
            _deathChecked = true;
            IsDead = Random.value < 0.2f;
        }
    }

    public override bool CanGrowOn(GroundType g)
        => Def.RequiredGround == null || Def.RequiredGround.Value == g;
    public override List<ItemStack> GetCost() => Def.Cost;

    public override List<ItemStack> Harvest()
    {
        return new List<ItemStack> { new ItemStack(ItemType.Pumpkin, YieldLevel) };
    }

    /// <summary>Dùng bởi SaveSystem khi restore.</summary>
    public void RestoreDead(bool dead)
    {
        IsDead = dead;
        _deathChecked = true; // ngăn roll chết lại khi Grow() tiếp tục
    }
}

// ── Cactus ─────────────────────────────────────────────────────
public class CactusPlant : PlantBase
{
    public static int YieldLevel = 1;
    public int Size { get; private set; }

    public CactusPlant() => Size = Random.Range(0, 10);

    private static CropDefinition Def => CropCatalog.Get(EntityType.Cactus);

    public override EntityType EntityType => EntityType.Cactus;
    public override float MaxGrowTime => Def.MaxGrowTime;
    public override bool CanGrowOn(GroundType g)
        => Def.RequiredGround == null || Def.RequiredGround.Value == g;
    public override List<ItemStack> GetCost() => Def.Cost;
    public override List<ItemStack> Harvest()
    {
        // GridManager owns the normal Cactus harvest because it must inspect
        // neighbouring plants and award the sorted group's size squared.
        // Keep this safe single-Cactus fallback for any future direct caller.
        return new List<ItemStack> { new ItemStack(ItemType.Cactus, YieldLevel) };
    }

    /// <summary>Dùng bởi SaveSystem khi restore.</summary>
    public void RestoreSize(int s) => Size = Mathf.Clamp(s, 0, 9);
}

// ── Factory ────────────────────────────────────────────────────
public static class PlantFactory
{
    public static PlantBase Create(EntityType entity)
    {
        switch (entity)
        {
            case EntityType.Sunflower: return new SunflowerPlant();
            case EntityType.Pumpkin: return new PumpkinPlant();
            case EntityType.Cactus: return new CactusPlant();
            default:
                // Mọi crop không có cơ chế đặc thù (Grass/Bush/Tree/Carrot,
                // và crop mới thêm sau này) đọc thẳng từ CropCatalog.
                CropDefinition def = CropCatalog.Get(entity);
                return def != null ? new GenericPlant(def) : null;
        }
    }
}

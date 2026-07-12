// Plants.cs  –  Tất cả cây + PlantFactory
// v2 - THÊM: bonus drop ngẫu nhiên cho các item trước đây "chết" (không
// có nguồn thu thập nào): Water, Fertilizer, Gold, Bone, WeirdSubstance.
// FIX: bí ngô chết trước đây khóa ô đất VĨNH VIỄN (CanHarvest luôn false
// khi IsDead, không có lệnh nào harvest được, chỉ clear() cả farm mới xóa
// được). Giờ bí ngô chết harvest được, cho Fertilizer thay vì Pumpkin.
using System.Collections.Generic;
using UnityEngine;

// ── Grass ──────────────────────────────────────────────────────
public class GrassPlant : PlantBase
{
    public static int YieldLevel = 1;
    public override EntityType EntityType => EntityType.Grass;
    public override float MaxGrowTime => 0.5f;
    public override bool CanGrowOn(GroundType g)
        => g == GroundType.Grassland || g == GroundType.Soil;
    public override List<ItemStack> GetCost() => new List<ItemStack>();
    public override List<ItemStack> Harvest()
    {
        var drops = new List<ItemStack> { new ItemStack(ItemType.Hay, YieldLevel) };
        // Cỏ còn đọng sương sớm - thỉnh thoảng cho thêm 1 Water
        if (Random.value < 0.08f)
            drops.Add(new ItemStack(ItemType.Water, 1));
        return drops;
    }
}

// ── Bush ───────────────────────────────────────────────────────
public class BushPlant : PlantBase
{
    public override EntityType EntityType => EntityType.Bush;
    public override float MaxGrowTime => 4f;
    public override bool CanGrowOn(GroundType g)
        => g == GroundType.Grassland || g == GroundType.Soil;
    public override List<ItemStack> GetCost() => new List<ItemStack>();
    public override List<ItemStack> Harvest()
    {
        var drops = new List<ItemStack> { new ItemStack(ItemType.Wood, 1) };
        // Lá mục dưới bụi cây - nguồn Fertilizer tự nhiên
        if (Random.value < 0.10f)
            drops.Add(new ItemStack(ItemType.Fertilizer, 1));
        return drops;
    }
}

// ── Tree ───────────────────────────────────────────────────────
public class TreePlant : PlantBase
{
    public static int YieldLevel = 1;
    public override EntityType EntityType => EntityType.Tree;
    public override float MaxGrowTime => 7f;
    public override bool CanGrowOn(GroundType g)
        => g == GroundType.Grassland || g == GroundType.Soil;
    public override List<ItemStack> GetCost() => new List<ItemStack>();
    public override List<ItemStack> Harvest()
    {
        var drops = new List<ItemStack> { new ItemStack(ItemType.Wood, 2 * YieldLevel) };
        // Đào quanh gốc cây đôi khi thấy xương cũ
        if (Random.value < 0.05f)
            drops.Add(new ItemStack(ItemType.Bone, 1));
        return drops;
    }
}

// ── Carrot ─────────────────────────────────────────────────────
public class CarrotPlant : PlantBase
{
    public static int YieldLevel = 1;
    public override EntityType EntityType => EntityType.Carrot;
    public override float MaxGrowTime => 6f;
    public override bool CanGrowOn(GroundType g) => g == GroundType.Soil;
    public override List<ItemStack> GetCost()
        => new List<ItemStack> { new ItemStack(ItemType.Hay, 1), new ItemStack(ItemType.Wood, 1) };
    public override List<ItemStack> Harvest()
        => new List<ItemStack> { new ItemStack(ItemType.Carrot, YieldLevel) };
}

// ── Sunflower ──────────────────────────────────────────────────
public class SunflowerPlant : PlantBase
{
    public int Petals { get; private set; } = 0;
    private float _petalTimer = 0f;

    public override EntityType EntityType => EntityType.Sunflower;
    public override float MaxGrowTime => 5f;

    public override void Grow(float dt, float waterLevel)
    {
        base.Grow(dt, waterLevel);
        if (IsFullyGrown)
        {
            _petalTimer += dt;
            if (_petalTimer >= 1f) { Petals = Mathf.Min(Petals + 1, 15); _petalTimer = 0f; }
        }
    }

    public override bool CanGrowOn(GroundType g) => g == GroundType.Soil;
    public override List<ItemStack> GetCost()
        => new List<ItemStack> { new ItemStack(ItemType.Carrot, 2) };
    public override List<ItemStack> Harvest()
    {
        float power = Petals == 15 ? 5 : 1;
        Petals = 0;
        var drops = new List<ItemStack> { new ItemStack(ItemType.Power, power) };
        // Phấn hoa hướng dương đôi khi kết tinh thành thứ gì đó lạ
        if (Random.value < 0.06f)
            drops.Add(new ItemStack(ItemType.WeirdSubstance, 1));
        return drops;
    }

    /// <summary>Dùng bởi SaveSystem khi restore.</summary>
    public void RestorePetals(int p) => Petals = Mathf.Clamp(p, 0, 15);
}

// ── Pumpkin ────────────────────────────────────────────────────
// BUG FIX: đã xóa protected override OnFirstFullyGrown (không có trong base)
// thay bằng override Grow() trực tiếp
public class PumpkinPlant : PlantBase
{
    public static int YieldLevel = 1;
    public bool IsDead { get; private set; }

    public override EntityType EntityType => EntityType.Pumpkin;
    public override float MaxGrowTime => 2f;

    // FIX QUAN TRỌNG: trước đây "IsFullyGrown && !IsDead" khiến bí ngô
    // chết KHÔNG BAO GIỜ harvest được -> ô đất bị khóa vĩnh viễn (không
    // lệnh nào xóa được ngoài clear() xóa sạch CẢ farm). Giờ cho harvest
    // cả khi chết, chỉ đổi loại item nhận được (xem Harvest() bên dưới).
    public override bool CanHarvest => IsFullyGrown;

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

    public override bool CanGrowOn(GroundType g) => g == GroundType.Soil;
    public override List<ItemStack> GetCost()
        => new List<ItemStack> { new ItemStack(ItemType.Carrot, 2) };

    public override List<ItemStack> Harvest()
    {
        // Bí ngô chết -> làm phân bón (thay vì rác không lấy được như trước)
        if (IsDead)
            return new List<ItemStack> { new ItemStack(ItemType.Fertilizer, 2) };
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

    public override EntityType EntityType => EntityType.Cactus;
    public override float MaxGrowTime => 1f;
    public override bool CanGrowOn(GroundType g) => g == GroundType.Soil;
    public override List<ItemStack> GetCost()
        => new List<ItemStack> { new ItemStack(ItemType.Pumpkin, 1) };
    public override List<ItemStack> Harvest()
    {
        var drops = new List<ItemStack> { new ItemStack(ItemType.Cactus, Size * Size * YieldLevel) };
        // Xương rồng lớn đôi khi mọc quanh mạch vàng nhỏ (cây "cao cấp" nhất)
        if (Random.value < 0.04f)
            drops.Add(new ItemStack(ItemType.Gold, 1));
        return drops;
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
            case EntityType.Grass: return new GrassPlant();
            case EntityType.Bush: return new BushPlant();
            case EntityType.Tree: return new TreePlant();
            case EntityType.Carrot: return new CarrotPlant();
            case EntityType.Sunflower: return new SunflowerPlant();
            case EntityType.Pumpkin: return new PumpkinPlant();
            case EntityType.Cactus: return new CactusPlant();
            default: return null;
        }
    }
}
// ═══════════════════════════════════════════════════════════════
// CropDefinition.cs – Dữ liệu chung cho các loại cây "đơn giản"
// (không có cơ chế đặc thù riêng) + catalog tra cứu theo EntityType.
//
// Sunflower/Pumpkin/Cactus vẫn giữ class riêng (Petals cố định lúc trồng,
// chết ngẫu nhiên, Size random lúc trồng - không nhét vừa khuôn data-driven),
// nhưng vẫn đăng ký CropDefinition ở đây để growTime/cost/ground dùng
// chung 1 nguồn duy nhất, không hardcode lặp lại ở 2 chỗ.
//
// Thêm crop MỚI (không có cơ chế đặc thù) chỉ cần thêm 1 entry vào
// CropCatalog bên dưới - không cần viết class C# riêng.
// ═══════════════════════════════════════════════════════════════
using System.Collections.Generic;

public class CropDefinition
{
    public EntityType Type;
    public string DisplayName;
    public float MaxGrowTime;

    // null = trồng được cả Grassland lẫn Soil (Grass/Bush/Tree).
    // Có giá trị = bắt buộc đúng loại đất đó (Carrot trở lên: Soil).
    public GroundType? RequiredGround;

    public List<ItemStack> Cost = new List<ItemStack>();

    // Sản lượng cơ bản = YieldItem x (BaseYieldAmount * YieldLevel).
    // YieldLevel là field thường (không static) - Research (Trees/Carrots)
    // chỉnh trực tiếp qua CropCatalog.Get(type).YieldLevel thay vì field
    // static trên từng class như trước.
    public ItemType YieldItem;
    public float BaseYieldAmount;
    public int YieldLevel = 1;

    // Rơi thêm 1 item hiếm với xác suất nhỏ - null = không có bonus drop.
    public ItemType? BonusDropItem;
    public float BonusDropChance;
}

public static class CropCatalog
{
    private static readonly Dictionary<EntityType, CropDefinition> _defs =
        new Dictionary<EntityType, CropDefinition>
    {
        {
            EntityType.Grass, new CropDefinition
            {
                Type = EntityType.Grass, DisplayName = "Grass", MaxGrowTime = 0.5f,
                RequiredGround = null, Cost = new List<ItemStack>(),
                YieldItem = ItemType.Hay, BaseYieldAmount = 1,
            }
        },
        {
            EntityType.Bush, new CropDefinition
            {
                Type = EntityType.Bush, DisplayName = "Bush", MaxGrowTime = 4f,
                RequiredGround = null, Cost = new List<ItemStack>(),
                YieldItem = ItemType.Wood, BaseYieldAmount = 1,
            }
        },
        {
            EntityType.Tree, new CropDefinition
            {
                Type = EntityType.Tree, DisplayName = "Tree", MaxGrowTime = 7f,
                RequiredGround = null, Cost = new List<ItemStack>(),
                YieldItem = ItemType.Wood, BaseYieldAmount = 2,
                BonusDropItem = ItemType.Bone, BonusDropChance = 0.05f,
            }
        },
        {
            EntityType.Carrot, new CropDefinition
            {
                Type = EntityType.Carrot, DisplayName = "Carrot", MaxGrowTime = 6f,
                RequiredGround = GroundType.Soil,
                Cost = new List<ItemStack> { new ItemStack(ItemType.Hay, 1), new ItemStack(ItemType.Wood, 1) },
                YieldItem = ItemType.Carrot, BaseYieldAmount = 1,
            }
        },

        // Sunflower/Pumpkin/Cactus: chỉ growTime/ground/cost dùng ở đây -
        // Harvest() và cơ chế đặc thù vẫn nằm trong class riêng (Plants.cs).
        {
            EntityType.Sunflower, new CropDefinition
            {
                Type = EntityType.Sunflower, DisplayName = "Sunflower", MaxGrowTime = 5f,
                RequiredGround = GroundType.Soil,
                // Một Carrot/seed giúp cột Carrot trong bài Sunflower tự nuôi
                // được cột hoa, kể cả save cũ đã tiêu hết 40 Carrot vào Research.
                Cost = new List<ItemStack> { new ItemStack(ItemType.Carrot, 1) },
            }
        },
        {
            EntityType.Pumpkin, new CropDefinition
            {
                Type = EntityType.Pumpkin, DisplayName = "Pumpkin", MaxGrowTime = 2f,
                RequiredGround = GroundType.Soil,
                Cost = new List<ItemStack> { new ItemStack(ItemType.Carrot, 2) },
            }
        },
        {
            EntityType.Cactus, new CropDefinition
            {
                Type = EntityType.Cactus, DisplayName = "Cactus", MaxGrowTime = 1f,
                RequiredGround = GroundType.Soil,
                Cost = new List<ItemStack> { new ItemStack(ItemType.Pumpkin, 1) },
            }
        },
    };

    public static CropDefinition Get(EntityType type)
    {
        CropDefinition def;
        return _defs.TryGetValue(type, out def) ? def : null;
    }
}

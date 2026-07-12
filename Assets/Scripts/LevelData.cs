// ═══════════════════════════════════════════════════════════════
// LevelData.cs  –  Định nghĩa tất cả levels + OOP concepts
// Static data, không cần ScriptableObject
// ═══════════════════════════════════════════════════════════════
using System.Collections.Generic;
using UnityEngine;

// ── Loại mục tiêu ─────────────────────────────────────────────
public enum ObjectiveType
{
    Collect,        // Gom đủ X item
    HarvestCount,   // Harvest X lần (bất kỳ cây gì)
    PlantTypes,     // Harvest ít nhất X loại cây khác nhau
    RunScript,      // Chạy script ít nhất 1 lần
    ScriptLines,    // Viết script có ít nhất X hàm def
}

// ── Dữ liệu 1 mục tiêu ────────────────────────────────────────
[System.Serializable]
public class Objective
{
    public ObjectiveType type;
    public string description;
    public ItemType targetItem;
    public float targetAmount;

    [System.NonSerialized] public float current;
    [System.NonSerialized] public bool completed;

    public float Progress => targetAmount > 0 ? Mathf.Clamp01(current / targetAmount) : 0f;
}

// ── Dữ liệu 1 level ───────────────────────────────────────────
public class LevelDef
{
    public int id;
    public string sceneName;
    public string title;
    public string subtitle;
    public string conceptTag;
    public string conceptExplain;
    public string hint;
    public string defaultCode;
    public int worldSize = 3;
    public float timeLimit = 0f;
    public List<Objective> objectives = new List<Objective>();
}

// ═══════════════════════════════════════════════════════════════
// Kho level
// ═══════════════════════════════════════════════════════════════
public static class LevelData
{
    public static readonly List<LevelDef> All = new List<LevelDef>
    {
        // ── Tutorial ────────────────────────────────────────────
        new LevelDef
        {
            id          = 0,
            sceneName   = "Tutorial",
            title       = "Hướng Dẫn",
            subtitle    = "Học cách điều khiển Drone",
            conceptTag  = "SEQUENCE",
            conceptExplain =
                "SEQUENCE (Trình tự)\n\n" +
                "Máy tính thực thi lệnh theo thứ tự từ trên xuống dưới.\n" +
                "Mỗi dòng là một lệnh. Thứ tự viết = thứ tự thực hiện.\n\n" +
                "Đây là nền tảng của mọi chương trình.",
            hint        = "Bấm nút Run để chạy code.",
            worldSize   = 3,
            timeLimit   = 0f,
            defaultCode =
                "# Chao mung den CodeFarm!\n" +
                "harvest()\n" +
                "move(North)\n" +
                "harvest()\n" +
                "move(East)\n" +
                "harvest()\n" +
                "move(South)\n" +
                "harvest()\n" +
                "move(West)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.RunScript,    description = "Bấm Run để chạy script lần đầu", targetAmount = 1 },
                new Objective { type = ObjectiveType.HarvestCount, description = "Harvest 5 lần", targetAmount = 5 },
                new Objective { type = ObjectiveType.Collect,      description = "Gom 10 Hay",
                    targetItem = ItemType.Hay, targetAmount = 10 },
            }
        },

        // ── Level 1: Vòng lặp ────────────────────────────────────
        new LevelDef
        {
            id          = 1,
            sceneName   = "GameScene",
            title       = "Nông Trại Cỏ",
            subtitle    = "Dùng vòng lặp thay vì viết lặp lại",
            conceptTag  = "LOOP",
            conceptExplain =
                "LOOP (Vòng lặp)\n\n" +
                "Thay vì viết harvest() nhiều lần,\n" +
                "ta dùng vòng lặp:\n\n" +
                "while True:\n    harvest()\n    move(North)\n\n" +
                "while True: chạy mãi mãi.",
            hint        = "Dùng while True: để drone không bao giờ dừng. Nhớ thụt đầu dòng!",
            worldSize   = 3,
            timeLimit   = 90f,
            defaultCode =
                "# Level 1: Dung vong lap thay vi viet lap lai\n" +
                "while True:\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    else:\n" +
                "        plant(Entities.Grass)\n" +
                "    move(North)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.Collect, description = "Gom 30 Hay",
                    targetItem = ItemType.Hay, targetAmount = 30 },
                new Objective { type = ObjectiveType.Collect, description = "Gom 10 Wood",
                    targetItem = ItemType.Wood, targetAmount = 10 },
            }
        },

        // ── Level 2: Hàm / Encapsulation ─────────────────────────
        new LevelDef
        {
            id          = 2,
            sceneName   = "GameScene",
            title       = "Khu Rừng Gỗ",
            subtitle    = "Đóng gói logic vào hàm (def)",
            conceptTag  = "FUNCTION",
            conceptExplain =
                "FUNCTION – Encapsulation (Đóng gói)\n\n" +
                "def farm_tile():\n    if can_harvest():\n        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n        plant(Entities.Tree)\n\n" +
                "Lợi ích: dễ đọc, dễ sửa, tái sử dụng được.\n" +
                "Đây là nền tảng của OOP: Class cũng là đóng gói!",
            hint        = "Viết def farm_tile(): rồi gọi farm_tile() trong while loop.",
            worldSize   = 3,
            timeLimit   = 0f,
            defaultCode =
                "# Level 2: Dong goi logic vao ham (def)\n" +
                "def farm_tree():\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        plant(Entities.Tree)\n\n" +
                "while True:\n" +
                "    farm_tree()\n" +
                "    move(North)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.Collect, description = "Gom 20 Wood",
                    targetItem = ItemType.Wood, targetAmount = 20 },
                new Objective { type = ObjectiveType.ScriptLines, description = "Viết script dùng ít nhất 1 hàm def",
                    targetAmount = 1 },
            }
        },

        // ── Level 3: Biến & Trạng thái ───────────────────────────
        new LevelDef
        {
            id          = 3,
            sceneName   = "GameScene",
            title       = "Cánh Đồng Carrot",
            subtitle    = "Dùng biến để lưu trạng thái",
            conceptTag  = "VARIABLE",
            conceptExplain =
                "VARIABLE (Biến)\n\n" +
                "count = 0\ncount = count + 1\n\n" +
                "Trong OOP, biến bên trong object gọi là Attribute/Field.\n" +
                "Ví dụ: SunflowerPlant.Petals (0→15), CactusPlant.Size (0→9).\n" +
                "Mỗi cây là một Object có State riêng!",
            hint        = "Dùng num_items(Items.Hay) để kiểm tra trước khi plant Carrot. Cần unlock Carrots trong Research trước!",
            worldSize   = 4,
            timeLimit   = 0f,
            defaultCode =
                "# Level 3: Bien giu trang thai\n" +
                "# Carrot can: 1 Hay + 1 Wood moi cay. Can unlock Carrots truoc!\n" +
                "def can_plant_carrot():\n" +
                "    return num_items(Items.Hay) >= 1 and num_items(Items.Wood) >= 1\n\n" +
                "while True:\n" +
                "    if get_ground_type() == Grounds.Grassland:\n" +
                "        till()\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        if can_plant_carrot():\n" +
                "            plant(Entities.Carrot)\n" +
                "        else:\n" +
                "            plant(Entities.Grass)\n" +
                "    move(North)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.Collect, description = "Gom 350 Carrot",
                    targetItem = ItemType.Carrot, targetAmount = 350 },
            }
        },

        // ── Level 4: Đa hình / Polymorphism ──────────────────────
        new LevelDef
        {
            id          = 4,
            sceneName   = "GameScene",
            title       = "Đa Sắc Trang Trại",
            subtitle    = "1 lệnh, nhiều hành vi khác nhau",
            conceptTag  = "POLYMORPHISM",
            conceptExplain =
                "POLYMORPHISM (Đa hình)\n\n" +
                "Cùng harvest() nhưng kết quả khác nhau tùy loại cây:\n" +
                "Grass.Harvest() → Hay, Tree.Harvest() → Wood,\n" +
                "Carrot.Harvest() → Carrot...\n\n" +
                "Trong C#: PlantBase.Harvest() là abstract method,\n" +
                "mỗi subclass override theo cách riêng.",
            hint        = "Viết 1 hàm farm_tile() duy nhất hoạt động cho mọi loại cây.",
            worldSize   = 4,
            timeLimit   = 0f,
            defaultCode =
                "# Level 4: Polymorphism - 1 ham, nhieu loai cay\n" +
                "def pick_plant():\n" +
                "    wood   = num_items(Items.Wood)\n" +
                "    hay    = num_items(Items.Hay)\n" +
                "    carrot = num_items(Items.Carrot)\n" +
                "    if carrot >= 2 and num_unlocked(Unlocks.Sunflowers) > 0:\n" +
                "        plant(Entities.Sunflower)\n" +
                "    elif hay >= 1 and wood >= 1 and num_unlocked(Unlocks.Carrots) > 0:\n" +
                "        plant(Entities.Carrot)\n" +
                "    elif hay < 30:\n" +
                "        plant(Entities.Grass)\n" +
                "    else:\n" +
                "        plant(Entities.Tree)\n\n" +
                "def farm_tile():\n" +
                "    if get_ground_type() == Grounds.Grassland:\n" +
                "        till()\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        pick_plant()\n\n" +
                "while True:\n" +
                "    farm_tile()\n" +
                "    move(North)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.PlantTypes, description = "Harvest 3+ loại cây khác nhau",
                    targetAmount = 3 },
                new Objective { type = ObjectiveType.Collect, description = "Gom 30 Carrot",
                    targetItem = ItemType.Carrot, targetAmount = 30 },
            }
        },

        // ── Level 5: Kế thừa / Inheritance ───────────────────────
        new LevelDef
        {
            id          = 5,
            sceneName   = "GameScene",
            title       = "Chuỗi Cactus",
            subtitle    = "Cây nào cũng kế thừa từ PlantBase",
            conceptTag  = "INHERITANCE",
            conceptExplain =
                "INHERITANCE (Kế thừa)\n\n" +
                "PlantBase (abstract)\n├── GrassPlant, TreePlant, CarrotPlant\n" +
                "├── SunflowerPlant (có thêm Petals)\n" +
                "├── PumpkinPlant (có thêm IsDead)\n" +
                "└── CactusPlant (có thêm Size)\n\n" +
                "Subclass ghi đè (override) theo cách riêng –\n" +
                "đây là lý do measure() trả về giá trị khác nhau tùy cây!",
            hint        = "Dùng measure() để đọc Size của Cactus hoặc Petals của Sunflower. Cần unlock Pumpkins + Cactus trước!",
            worldSize   = 5,
            timeLimit   = 0f,
            defaultCode =
                "# Level 5: Inheritance - moi cay co dac tinh RIENG\n" +
                "def farm_sunflower():\n" +
                "    e = get_entity_type()\n" +
                "    if e == Entities.Sunflower:\n" +
                "        if can_harvest() and measure() >= 15:\n" +
                "            harvest()\n" +
                "    elif e == Entities.None:\n" +
                "        if num_items(Items.Carrot) >= 2:\n" +
                "            plant(Entities.Sunflower)\n\n" +
                "def farm_cactus():\n" +
                "    e = get_entity_type()\n" +
                "    if e == Entities.Cactus:\n" +
                "        if can_harvest():\n" +
                "            harvest()\n" +
                "    elif e == Entities.None:\n" +
                "        if num_items(Items.Pumpkin) >= 1:\n" +
                "            plant(Entities.Cactus)\n" +
                "        elif num_items(Items.Carrot) >= 2:\n" +
                "            plant(Entities.Pumpkin)\n\n" +
                "while True:\n" +
                "    if get_ground_type() == Grounds.Grassland:\n" +
                "        till()\n" +
                "    p = get_pos_x()\n" +
                "    if p < get_world_size() / 2:\n" +
                "        farm_sunflower()\n" +
                "    else:\n" +
                "        farm_cactus()\n" +
                "    move(North)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.Collect, description = "Gom 50 Cactus",
                    targetItem = ItemType.Cactus, targetAmount = 50 },
                new Objective { type = ObjectiveType.Collect, description = "Gom 20 Power",
                    targetItem = ItemType.Power, targetAmount = 20 },
            }
        },

        // ── Level 6: OOP Design / Sandbox ────────────────────────
        new LevelDef
        {
            id          = 6,
            sceneName   = "GameScene",
            title       = "Thiết Kế Trang Trại",
            subtitle    = "Tư duy hướng đối tượng",
            conceptTag  = "OOP DESIGN",
            conceptExplain =
                "OOP DESIGN (Tư duy đối tượng)\n\n" +
                "Object = Data + Behavior\n" +
                "Drone = object điều khiển, PlantBase = abstract class,\n" +
                "Grid = container của nhiều object, Inventory = quản lý data.\n\n" +
                "Nhiệm vụ: thiết kế script tối ưu nhất có thể!",
            hint        = "Thử chia farm thành vùng chuyên biệt: Hay / Wood / Carrot / Cactus.",
            worldSize   = 6,
            timeLimit   = 0f,
            defaultCode =
                "# Level 6: OOP Design - chia farm thanh zone chuyen biet\n" +
                "def get_zone():\n" +
                "    x = get_pos_x()\n" +
                "    size = get_world_size()\n" +
                "    if x < size / 3:\n" +
                "        return 0\n" +
                "    elif x < 2 * size / 3:\n" +
                "        return 1\n" +
                "    else:\n" +
                "        return 2\n\n" +
                "def farm_zone_0():\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        if num_items(Items.Wood) < 30:\n" +
                "            plant(Entities.Tree)\n" +
                "        else:\n" +
                "            plant(Entities.Grass)\n\n" +
                "def farm_zone_1():\n" +
                "    if get_ground_type() == Grounds.Grassland:\n" +
                "        till()\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        if num_items(Items.Hay) >= 1 and num_items(Items.Wood) >= 1:\n" +
                "            plant(Entities.Carrot)\n\n" +
                "def farm_zone_2():\n" +
                "    if get_ground_type() == Grounds.Grassland:\n" +
                "        till()\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        if num_items(Items.Pumpkin) >= 1:\n" +
                "            plant(Entities.Cactus)\n" +
                "        elif num_items(Items.Carrot) >= 2:\n" +
                "            plant(Entities.Pumpkin)\n\n" +
                "while True:\n" +
                "    z = get_zone()\n" +
                "    if z == 0:\n" +
                "        farm_zone_0()\n" +
                "    elif z == 1:\n" +
                "        farm_zone_1()\n" +
                "    else:\n" +
                "        farm_zone_2()\n" +
                "    move(North)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.Collect, description = "Gom 100 Carrot",
                    targetItem = ItemType.Carrot, targetAmount = 100 },
                new Objective { type = ObjectiveType.Collect, description = "Gom 100 Cactus",
                    targetItem = ItemType.Cactus, targetAmount = 100 },
                new Objective { type = ObjectiveType.PlantTypes, description = "Harvest 5 loại cây khác nhau",
                    targetAmount = 5 },
            }
        },
    };

    public static LevelDef Get(int id)
        => All.Find(l => l.id == id);
}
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
    VariableAssignments, // Gán giá trị cho ít nhất X biến
    ScriptFunctionCalls, // Gọi ít nhất X lần một hàm API cụ thể trong source hợp lệ
    ResearchUnlock, // Mở ít nhất X level của một Research cụ thể
    MoveCount,      // Số bước di chuyển thành công trong bài hiện tại
    MoveDirections, // Số hướng khác nhau đã dùng để di chuyển thành công
    ReachMazeTreasure, // Đi tới ô kho báu của mê cung campaign
}

// ── Dữ liệu 1 mục tiêu ────────────────────────────────────────
[System.Serializable]
public class Objective
{
    public ObjectiveType type;
    public string description;
    public ItemType targetItem;
    public UnlockType targetUnlock;
    public string targetFunction;
    public float targetAmount;
    // Một số tài nguyên (đặc biệt là Power) được gameplay tự động tiêu trong
    // lúc script đang chạy. Với các objective này, đếm tổng lượng kiếm được
    // thay vì số dư hiện tại để người chơi không bị mắc trong vòng lặp vô hạn.
    public bool countPositiveGains;

    [System.NonSerialized] public float current;
    [System.NonSerialized] public bool completed;

    public float Progress => targetAmount > 0 ? Mathf.Clamp01(current / targetAmount) : 0f;
}

/// <summary>
/// Mê cung cố định dành cho một bài học campaign. Mỗi wall mask dùng các bit
/// North=1, East=2, South=4, West=8 và được lưu theo thứ tự y-major.
/// </summary>
public sealed class MazeChallengeDef
{
    public int size;
    public Vector2Int entry;
    public Vector2Int treasure;
    public int[] wallMasks;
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
    public string storyLog;   // Mảnh log bí ẩn hiện ở overlay "Level hoàn thành!"
    public string defaultCode;
    public int worldSize = 3;
    public float timeLimit = 0f;
    public MazeChallengeDef mazeChallenge;
    public List<Objective> objectives = new List<Objective>();
}

// ═══════════════════════════════════════════════════════════════
// Kho level
// ═══════════════════════════════════════════════════════════════
public static class LevelData
{
    // Hai mê cung mới là thử thách bonus. Giữ mốc Sandbox ở bài gốc cuối
    // để save đã hoàn thành bảy bài cũ không bị khóa lại.
    public const int CoreCurriculumLastLevelId = 6;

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
            storyLog    = "LOG khôi phục: \"LAST OPERATOR: ??? — MEMORY WIPE\"",
            worldSize   = 3,
            timeLimit   = 0f,
            defaultCode =
                "# Bai 1: farm den khi du 10 Hay roi tu dung\n" +
                "while num_items(Items.Hay) < 10:\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        plant(Entities.Grass)\n" +
                "    move(North)",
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
            title       = "Nông Trại Cỏ & Gỗ",
            subtitle    = "Dùng vòng lặp và điều kiện thay vì viết lặp lại",
            conceptTag  = "LOOP",
            conceptExplain =
                "LOOP (Vòng lặp)\n\n" +
                "Thay vì viết harvest() nhiều lần,\n" +
                "ta dùng vòng lặp:\n\n" +
                "while True:\n    harvest()\n    move(North)\n\n" +
                "while True: chạy mãi mãi.",
            hint        = "Dùng while True: để lặp mãi. Trồng Bush ở một hàng để có Wood, Grass ở các hàng còn lại để có Hay.",
            storyLog    = "LOG: kỹ sư cũ từng để Drone lặp việc không ngừng nghỉ...",
            worldSize   = 3,
            timeLimit   = 90f,
            defaultCode =
                "# Level 1: Vong lap + dieu kien\n" +
                "# Hang y = 0 trong Bush lay Wood; cac hang khac trong Grass lay Hay.\n" +
                "while True:\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    else:\n" +
                "        if get_pos_y() == 0:\n" +
                "            plant(Entities.Bush)\n" +
                "        else:\n" +
                "            plant(Entities.Grass)\n" +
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
            hint        = "Mở Trees trong Research, rồi viết def farm_tile() và gọi hàm đó trong while loop.",
            storyLog    = "LOG: hàng chục routine tự chế được tìm thấy trong bộ nhớ cũ.",
            worldSize   = 3,
            timeLimit   = 0f,
            defaultCode =
                "# Level 2: Dong goi logic vao ham (def)\n" +
                "# Mo Trees trong Research. Cot x = 0 trong Grass lay Hay, cot con lai trong Tree lay Wood.\n" +
                "def farm_tree():\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        if get_pos_x() == 0:\n" +
                "            plant(Entities.Grass)\n" +
                "        else:\n" +
                "            plant(Entities.Tree)\n\n" +
                "while True:\n" +
                "    farm_tree()\n" +
                "    move(North)\n" +
                "    # Khi quay lai hang 0, chuyen sang cot ke tiep.\n" +
                "    if get_pos_y() == 0:\n" +
                "        move(East)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.ResearchUnlock, description = "Mở Trees trong Research",
                    targetUnlock = UnlockType.Trees, targetAmount = 1 },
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
            hint        = "Mở Carrots trong Research. Lưu Hay và Wood vào biến, rồi dành cột riêng cho Grass, Bush và Carrot.",
            storyLog    = "LOG: dữ liệu nông trại đột ngột đổi khác, ngay trước khi mất tích.",
            worldSize   = 4,
            timeLimit   = 0f,
            defaultCode =
                "# Level 3: Bien giu trang thai\n" +
                "# Mo Carrots trong Research. x = 0 trong Bush, x = 1 trong Grass, con lai trong Carrot.\n" +
                "while True:\n" +
                "    hay = num_items(Items.Hay)\n" +
                "    wood = num_items(Items.Wood)\n" +
                "    if get_ground_type() == Grounds.Grassland:\n" +
                "        till()\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        if get_pos_x() == 0:\n" +
                "            plant(Entities.Bush)\n" +
                "        elif get_pos_x() == 1:\n" +
                "            plant(Entities.Grass)\n" +
                "        elif hay >= 1 and wood >= 1 and num_unlocked(Unlocks.Carrots) > 0:\n" +
                "            plant(Entities.Carrot)\n" +
                "        else:\n" +
                "            plant(Entities.Grass)\n" +
                "    move(North)\n" +
                "    # Quet het cot hien tai roi moi sang cot ke.\n" +
                "    if get_pos_y() == 0:\n" +
                "        move(East)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.ResearchUnlock, description = "Mở Carrots trong Research",
                    targetUnlock = UnlockType.Carrots, targetAmount = 1 },
                new Objective { type = ObjectiveType.VariableAssignments, description = "Dùng ít nhất 2 biến (hay và wood)",
                    targetAmount = 2 },
                new Objective { type = ObjectiveType.Collect, description = "Gom 40 Carrot",
                    targetItem = ItemType.Carrot, targetAmount = 40 },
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
            hint        = "Dùng 20 trong 40 Carrot của Bài trước để mở Sunflowers; 20 Carrot còn lại đủ trồng một field 10 hoa. Một farm_tile() sẽ xử lý Bush, Grass, Carrot và Sunflower theo từng cột.",
            storyLog    = "LOG: kỹ sư cũ thử cho Drone xử lý nhiều loại cây cùng lúc — đúng lúc sự cố xảy ra.",
            worldSize   = 4,
            timeLimit   = 0f,
            defaultCode =
                "# Level 4: Polymorphism - 1 ham, nhieu loai cay\n" +
                "# x=0 Bush, x=1 Grass, x=2 Carrot, x=3 Sunflower.\n" +
                "def pick_plant():\n" +
                "    x = get_pos_x()\n" +
                "    if x == 0:\n" +
                "        plant(Entities.Bush)\n" +
                "    elif x == 1:\n" +
                "        plant(Entities.Grass)\n" +
                "    elif x == 2:\n" +
                "        if num_items(Items.Hay) >= 1 and num_items(Items.Wood) >= 1:\n" +
                "            plant(Entities.Carrot)\n" +
                "    elif num_items(Items.Carrot) >= 1 and num_unlocked(Unlocks.Sunflowers) > 0:\n" +
                "        plant(Entities.Sunflower)\n\n" +
                "def farm_tile():\n" +
                "    if get_ground_type() == Grounds.Grassland:\n" +
                "        till()\n" +
                "    if can_harvest():\n" +
                "        harvest()\n" +
                "    elif get_entity_type() == Entities.None:\n" +
                "        pick_plant()\n\n" +
                "while True:\n" +
                "    farm_tile()\n" +
                "    move(North)\n" +
                "    if get_pos_y() == 0:\n" +
                "        move(East)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.ResearchUnlock, description = "Mở Sunflowers trong Research",
                    targetUnlock = UnlockType.Sunflowers, targetAmount = 1 },
                new Objective { type = ObjectiveType.PlantTypes, description = "Harvest 4 loại cây trong cùng farm",
                    targetAmount = 4 },
                new Objective { type = ObjectiveType.Collect, description = "Thu tổng cộng 12 Power từ Sunflower",
                    targetItem = ItemType.Power, targetAmount = 12, countPositiveGains = true },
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
                "PlantBase (abstract)\n├── GenericPlant (Grass, Tree, Carrot...)\n" +
                "├── SunflowerPlant (có thêm Petals)\n" +
                "├── PumpkinPlant (có thêm IsDead)\n" +
                "└── CactusPlant (có thêm Size)\n\n" +
                "Subclass ghi đè (override) theo cách riêng –\n" +
                "đây là lý do measure() trả về giá trị khác nhau tùy cây!",
            hint        = "Mở Pumpkins, chạy farm đến khi harvest Pumpkin đầu tiên, rồi mở Cactus. measure() đọc state để đổi chỗ Cactus.",
            storyLog    = "LOG gần như đầy đủ... nhưng phần cuối vẫn bị hỏng.",
            worldSize   = 5,
            timeLimit   = 0f,
            defaultCode =
                "# Level 5: Inheritance - moi cay co dac tinh RIENG\n" +
                "# x=0 Bush, x=1 Grass, x=2 Carrot, x=3 Sunflower, x=4 Cactus.\n" +
                "def farm_common():\n" +
                "    e = get_entity_type()\n" +
                "    x = get_pos_x()\n" +
                "    if x == 3 and e == Entities.Sunflower:\n" +
                "        petals = measure()\n" +
                "        if can_harvest() and petals >= 12:\n" +
                "            harvest()\n" +
                "    elif can_harvest():\n" +
                "        harvest()\n" +
                "    elif e == Entities.None:\n" +
                "        if x == 0:\n" +
                "            plant(Entities.Bush)\n" +
                "        elif x == 1:\n" +
                "            plant(Entities.Grass)\n" +
                "        elif x == 2 and num_items(Items.Hay) >= 1 and num_items(Items.Wood) >= 1:\n" +
                "            plant(Entities.Carrot)\n" +
                "        elif x == 3 and num_items(Items.Carrot) >= 1:\n" +
                "            plant(Entities.Sunflower)\n\n" +
                "def farm_cactus():\n" +
                "    e = get_entity_type()\n" +
                "    if e == Entities.Cactus:\n" +
                "        size = measure()\n" +
                "        north = measure(North)\n" +
                "        south = measure(South)\n" +
                "        if north != None and size > north:\n" +
                "            swap(North)\n" +
                "        elif south != None and size < south:\n" +
                "            swap(South)\n" +
                "        elif can_harvest():\n" +
                "            harvest()\n" +
                "    elif e == Entities.Pumpkin:\n" +
                "        if can_harvest():\n" +
                "            harvest()\n" +
                "    elif e == Entities.DeadPumpkin:\n" +
                "        plant(Entities.Pumpkin)\n" +
                "    elif e == Entities.None:\n" +
                "        if num_items(Items.Pumpkin) >= 1:\n" +
                "            plant(Entities.Cactus)\n" +
                "        elif num_items(Items.Carrot) >= 2:\n" +
                "            plant(Entities.Pumpkin)\n\n" +
                "while True:\n" +
                "    if get_ground_type() == Grounds.Grassland:\n" +
                "        till()\n" +
                "    if get_pos_x() == 4:\n" +
                "        farm_cactus()\n" +
                "    else:\n" +
                "        farm_common()\n" +
                "    move(North)\n" +
                "    if get_pos_y() == 0:\n" +
                "        move(East)",
            objectives  = new List<Objective>
            {
                new Objective { type = ObjectiveType.ResearchUnlock, description = "Mở Pumpkins trong Research",
                    targetUnlock = UnlockType.Pumpkins, targetAmount = 1 },
                new Objective { type = ObjectiveType.ResearchUnlock, description = "Mở Cactus trong Research",
                    targetUnlock = UnlockType.Cactus, targetAmount = 1 },
                new Objective { type = ObjectiveType.ScriptFunctionCalls, description = "Dùng measure() để đọc state của cây",
                    targetFunction = "measure", targetAmount = 1 },
                new Objective { type = ObjectiveType.Collect, description = "Gom 25 Cactus từ chuỗi đã sắp xếp",
                    targetItem = ItemType.Cactus, targetAmount = 25 },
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
            storyLog    = "Không còn log nào nữa. Phần còn lại — do bạn viết tiếp.",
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
                "    move(North)\n" +
                "    if get_pos_y() == 0:\n" +
                "        move(East)",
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

        // ── Level 7: Điều hướng bốn hướng ───────────────────────
        new LevelDef
        {
            id          = 7,
            sceneName   = "GameScene",
            title       = "Mê Cung Bốn Hướng",
            subtitle    = "Biến một tuyến đường dài thành dữ liệu để Drone tự thực thi",
            conceptTag  = "NAVIGATION",
            conceptExplain =
                "NAVIGATION (Điều hướng)\n\n" +
                "move(direction) thay đổi vị trí đúng một ô khi lối đi không bị chặn.\n" +
                "Một danh sách hướng có thể mô tả cả tuyến đường; vòng lặp sẽ thực thi " +
                "từng bước thay vì lặp lại hàng chục dòng move().\n\n" +
                "Trong mê cung, Drone không đi xuyên tường và không wrap qua mép bản đồ.",
            hint        = "Chạy route mẫu, quan sát đủ North / East / South / West và đưa Drone tới rương.",
            storyLog    = "LOG: hệ thống định vị đã khôi phục — bốn vector phương hướng phản hồi ổn định.",
            worldSize   = 5,
            timeLimit   = 0f,
            mazeChallenge = new MazeChallengeDef
            {
                size = 5,
                entry = new Vector2Int(0, 0),
                treasure = new Vector2Int(4, 4),
                wallMasks = new[]
                {
                    14, 13, 4, 5, 6,
                    10, 12, 1, 6, 10,
                    8, 3, 12, 3, 11,
                    10, 14, 8, 5, 6,
                    9, 3, 9, 7, 11,
                }
            },
            defaultCode =
                "# Bai 8: bien ca tuyen duong thanh du lieu\n" +
                "route = [North, North, East, South, East, East, North, West, North, East, East, North]\n" +
                "step = 0\n" +
                "while not can_harvest():\n" +
                "    move(route[step])\n" +
                "    step = step + 1",
            objectives = new List<Objective>
            {
                new Objective { type = ObjectiveType.MoveCount,
                    description = "Di chuyển thành công ít nhất 12 bước", targetAmount = 12 },
                new Objective { type = ObjectiveType.MoveDirections,
                    description = "Sử dụng đủ North, East, South và West", targetAmount = 4 },
                new Objective { type = ObjectiveType.ReachMazeTreasure,
                    description = "Đưa Drone tới rương cuối mê cung", targetAmount = 1 },
            }
        },

        // ── Level 8: Bộ giải mê cung bằng cảm biến ───────────────
        new LevelDef
        {
            id          = 8,
            sceneName   = "GameScene",
            title       = "Bộ Giải Mê Cung",
            subtitle    = "Dùng can_move() để phản ứng với tường thay vì thuộc lòng đường đi",
            conceptTag  = "PATHFINDING",
            conceptExplain =
                "PATHFINDING (Tìm đường)\n\n" +
                "can_move(direction) cho biết một bước có hợp lệ trước khi Drone di chuyển.\n" +
                "Thuật toán bám tường phải giữ hướng hiện tại, thử rẽ phải, đi thẳng, " +
                "hoặc quay trái khi gặp ngõ cụt.\n\n" +
                "Cùng một đoạn code có thể giải mọi mê cung liên thông dạng này.",
            hint        = "Giữ facing từ 0..3, ưu tiên hướng bên phải rồi đi thẳng; can_move() sẽ đọc tường.",
            storyLog    = "LOG: Drone không còn ghi nhớ một lối đi — nó đã biết tự tìm đường.",
            worldSize   = 6,
            timeLimit   = 0f,
            mazeChallenge = new MazeChallengeDef
            {
                size = 6,
                entry = new Vector2Int(0, 0),
                treasure = new Vector2Int(5, 5),
                wallMasks = new[]
                {
                    14, 12, 5, 5, 6, 14,
                    10, 9, 6, 13, 1, 2,
                    9, 6, 9, 4, 6, 10,
                    14, 9, 6, 10, 10, 10,
                    8, 7, 10, 11, 10, 10,
                    9, 5, 1, 5, 3, 11,
                }
            },
            defaultCode =
                "# Bai 9: bo giai me cung bam tuong ben phai\n" +
                "directions = [North, East, South, West]\n" +
                "facing = 0\n" +
                "while not can_harvest():\n" +
                "    right = (facing + 1) % 4\n" +
                "    if can_move(directions[right]):\n" +
                "        facing = right\n" +
                "        move(directions[facing])\n" +
                "    elif can_move(directions[facing]):\n" +
                "        move(directions[facing])\n" +
                "    else:\n" +
                "        facing = (facing + 3) % 4",
            objectives = new List<Objective>
            {
                new Objective { type = ObjectiveType.MoveCount,
                    description = "Di chuyển thành công ít nhất 26 bước", targetAmount = 26 },
                new Objective { type = ObjectiveType.MoveDirections,
                    description = "Đi qua mê cung bằng đủ 4 hướng", targetAmount = 4 },
                new Objective { type = ObjectiveType.ScriptFunctionCalls,
                    description = "Dùng can_move() để kiểm tra tường",
                    targetFunction = "can_move", targetAmount = 1 },
                new Objective { type = ObjectiveType.ReachMazeTreasure,
                    description = "Đưa Drone tới rương bằng thuật toán", targetAmount = 1 },
            }
        },
    };

    public static LevelDef Get(int id)
        => All.Find(l => l.id == id);

    /// <summary>
    /// True khi đã hoàn thành curriculum gốc. Hai mê cung là thử thách bonus,
    /// vì vậy người chơi cũ đã xong bảy bài vẫn giữ quyền vào Sandbox.
    /// </summary>
    public static bool IsCurriculumComplete(int highestLevel)
    {
        return highestLevel > CoreCurriculumLastLevelId;
    }
}

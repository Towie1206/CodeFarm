// GridManager.cs  –  Quản lý lưới + hiển thị màu tile rõ hơn
// FIX: checkerboard effect để phân biệt ô, màu harvest-ready sáng rõ hơn
using System;
using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static MaterialPropertyBlock _tileColorBlock;
    public int WorldSize { get; private set; }
    private GridTile[,] _tiles;

    [Header("Tile Prefabs")]
    public GameObject grassTilePrefab;
    public GameObject soilTilePrefab;

    private Dictionary<Vector2Int, GameObject> _tileObjects
        = new Dictionary<Vector2Int, GameObject>();

    // Theo dõi hình 3D của cây (PlantVisualizer) trên từng ô, song song
    // với _tileObjects. Tách riêng vì cây có thể bị trồng/thu hoạch nhiều
    // lần trong khi tile vẫn giữ nguyên.
    private Dictionary<Vector2Int, GameObject> _plantVisuals
        = new Dictionary<Vector2Int, GameObject>();

    // A non-maximum Sunflower harvest consumes the bonus for exactly the next
    // Sunflower harvest. This is farm state, not Drone-local state, so every
    // worker observes the same field discipline.
    private bool _sunflowerBonusSuppressed;
    public bool IsSunflowerBonusSuppressed => _sunflowerBonusSuppressed;

    // ── Bảng màu ──────────────────────────────────────────────
    // Grassland không có cây
    private static readonly Color C_GRASS_A = new Color(0.25f, 0.55f, 0.18f); // ô sáng
    private static readonly Color C_GRASS_B = new Color(0.22f, 0.48f, 0.15f); // ô tối  (checkerboard)
    // Soil không có cây
    private static readonly Color C_SOIL_A = new Color(0.48f, 0.30f, 0.13f);
    private static readonly Color C_SOIL_B = new Color(0.40f, 0.25f, 0.10f);
    // Đang lớn (growing) – xanh lá nhạt
    private static readonly Color C_GROWING = new Color(0.50f, 0.78f, 0.28f);
    // Harvest ready – màu theo loại cây, rõ và sáng
    private static readonly Color C_GRASS_RDY = new Color(0.15f, 0.95f, 0.25f);  // xanh neon
    private static readonly Color C_TREE_RDY = new Color(0.08f, 0.50f, 0.08f);  // xanh đậm
    private static readonly Color C_CARROT = new Color(1.00f, 0.50f, 0.00f);  // cam
    private static readonly Color C_SUNFLOWER = new Color(1.00f, 0.92f, 0.00f);  // vàng
    private static readonly Color C_PUMPKIN = new Color(0.95f, 0.40f, 0.05f);  // cam đỏ
    private static readonly Color C_CACTUS = new Color(0.10f, 0.80f, 0.45f);  // xanh ngọc
    private static readonly Color C_DEAD = new Color(0.30f, 0.15f, 0.08f);  // nâu đen (dead pumpkin)

    public Action OnGridChanged;

    // ─────────────────────────────────────────────────────────
    public void Initialize(int size)
    {
        WorldSize = size;
        _sunflowerBonusSuppressed = false;
        _tiles = new GridTile[size, size];
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
                _tiles[x, y] = new GridTile(x, y);
        RebuildVisuals();
    }

    public void Resize(int newSize)
    {
        // The campaign farm is persistent across lessons. A replay of an
        // earlier lesson must not crop away tiles outside that lesson's
        // smaller board. Resize therefore has grow-only semantics.
        if (newSize <= WorldSize) return;

        GridTile[,] nt = new GridTile[newSize, newSize];
        for (int x = 0; x < newSize; x++)
            for (int y = 0; y < newSize; y++)
                nt[x, y] = (x < WorldSize && y < WorldSize) ? _tiles[x, y] : new GridTile(x, y);
        WorldSize = newSize;
        _tiles = nt;
        RebuildVisuals();
        OnGridChanged?.Invoke();
    }

    public void Clear()
    {
        _sunflowerBonusSuppressed = false;
        for (int x = 0; x < WorldSize; x++)
            for (int y = 0; y < WorldSize; y++)
                _tiles[x, y] = new GridTile(x, y);
        RebuildVisuals();
        OnGridChanged?.Invoke();
    }

    // ── Tile access ───────────────────────────────────────────
    public GridTile GetTile(int x, int y) => IsInBounds(x, y) ? _tiles[x, y] : null;
    public GridTile GetTile(Vector2Int p) => GetTile(p.x, p.y);
    public bool IsInBounds(int x, int y) => x >= 0 && x < WorldSize && y >= 0 && y < WorldSize;

    /// <summary>
    /// Normal farms wrap, so every direction is traversable. An active Maze
    /// overlays walls between tiles and becomes the authoritative movement
    /// rule for every Drone sharing this GridManager.
    /// </summary>
    public bool CanMove(Vector2Int from, Direction direction)
    {
        MazeManager maze = GameManager.Instance != null ? GameManager.Instance.mazeManager : null;
        return maze == null || maze.CanMove(from, direction);
    }

    // ── Actions ───────────────────────────────────────────────

    /// <summary>
    /// Till 1 chiều: Grassland → Soil. Gọi từ Drone.DoTill().
    /// FIX: bản cũ toggle 2 chiều → script vô tình untill khi gọi lặp.
    /// </summary>
    public void TillToSoil(int x, int y)
    {
        GridTile t = GetTile(x, y);
        if (t == null) return;
        if (t.GroundType == GroundType.Grassland)
            t.GroundType = GroundType.Soil;
    }

    /// <summary>Toggle (giữ lại để tương thích nếu có code khác dùng).</summary>
    public void Till(int x, int y)
    {
        GridTile t = GetTile(x, y);
        if (t == null) return;
        t.GroundType = t.GroundType == GroundType.Grassland ? GroundType.Soil : GroundType.Grassland;
    }

    public bool PlantAt(int x, int y, EntityType entity)
    {
        GridTile t = GetTile(x, y);
        if (t == null) return false;

        // A dead Pumpkin is deliberately replaceable by a new Pumpkin. This
        // lets an automation repair one failed tile in a prospective mega
        // farm instead of clearing all of its healthy neighbours.
        PumpkinPlant deadPumpkin = t.Plant as PumpkinPlant;
        bool replacesDeadPumpkin = entity == EntityType.Pumpkin &&
            deadPumpkin != null && deadPumpkin.IsDead;
        if (t.HasPlant && !replacesDeadPumpkin) return false;

        PlantBase plant = PlantFactory.Create(entity);
        if (plant == null || !plant.CanGrowOn(t.GroundType)) return false;
        if (replacesDeadPumpkin)
            DestroyPlantVisual(x, y);
        t.Plant = plant;
        plant.SetPosition(x, y);
        GenericPlant generic = plant as GenericPlant;
        if (generic != null)
            generic.ConfigureCompanion(WorldSize);

        SpawnPlantVisual(x, y, entity);
        return true;
    }

    public List<ItemStack> HarvestAt(int x, int y)
    {
        GridTile t = GetTile(x, y);
        if (t == null || !t.HasPlant || !t.Plant.CanHarvest) return null;
        PlantBase harvestedPlant = t.Plant;

        // Cacti are the game's algorithmic crop. A correctly ordered
        // connected region harvests as one group and pays by group size,
        // rather than by the random size shown by measure().
        if (t.EntityType == EntityType.Cactus)
            return ConvertFertilizedYield(harvestedPlant,
                HarvestCactusAt(new Vector2Int(x, y)));

        if (t.EntityType == EntityType.Sunflower)
            return ConvertFertilizedYield(harvestedPlant,
                HarvestSunflowerAt(new Vector2Int(x, y)));

        // A ready, living Pumpkin harvests the largest all-living square
        // containing this tile. This turns farm layout and dead-tile repair
        // into an algorithmic growth loop rather than a one-crop payout.
        if (t.EntityType == EntityType.Pumpkin)
            return ConvertFertilizedYield(harvestedPlant,
                HarvestPumpkinAt(new Vector2Int(x, y)));

        GenericPlant genericPlant = t.Plant as GenericPlant;
        List<ItemStack> drops = t.Plant.Harvest();
        if (genericPlant != null && HasPolycultureHit(genericPlant) && drops.Count > 0)
            drops[0].amount *= GetPolycultureMultiplier();
        t.Plant = null;

        DestroyPlantVisual(x, y);
        return ConvertFertilizedYield(harvestedPlant, drops);
    }

    /// <summary>
    /// A fertilized plant keeps its normal harvest total but converts half of
    /// the primary yield into WeirdSubstance. Secondary random drops are not
    /// converted, preserving their independent probabilities.
    /// </summary>
    private static List<ItemStack> ConvertFertilizedYield(PlantBase plant, List<ItemStack> drops)
    {
        if (plant == null || !plant.IsFertilized || drops == null || drops.Count == 0)
            return drops;

        ItemStack primary = drops[0];
        float weirdAmount = primary.amount * 0.5f;
        if (weirdAmount <= 0f) return drops;

        primary.amount -= weirdAmount;
        for (int i = 0; i < drops.Count; i++)
        {
            if (drops[i].item == ItemType.WeirdSubstance)
            {
                drops[i].amount += weirdAmount;
                return drops;
            }
        }

        drops.Add(new ItemStack(ItemType.WeirdSubstance, weirdAmount));
        return drops;
    }

    /// <summary>
    /// Returns the requested entity and target tile for the ordinary crop at a
    /// position. Script access is gated by Drone/Interpreter, while the yield
    /// effect itself is intentionally active before Polyculture Research.
    /// </summary>
    public List<object> GetCompanionAt(Vector2Int position)
    {
        GenericPlant plant = GetTile(position)?.Plant as GenericPlant;
        if (plant == null || !plant.HasCompanionPreference) return null;
        return new List<object>
        {
            plant.CompanionEntity,
            (double)plant.CompanionPosition.x,
            (double)plant.CompanionPosition.y
        };
    }

    private bool HasPolycultureHit(GenericPlant plant)
    {
        GridTile companionTile = GetTile(plant.CompanionPosition);
        return companionTile != null && companionTile.EntityType == plant.CompanionEntity;
    }

    /// <summary>
    /// Lucky companion hits pay 5x before Research. Each unlocked tier doubles
    /// that multiplier; level one therefore exposes the documented 10x yield.
    /// </summary>
    public float GetPolycultureMultiplier()
    {
        UnlockSystem unlocks = GameManager.Instance != null ? GameManager.Instance.unlocks : null;
        int level = unlocks != null ? unlocks.NumUnlocked(UnlockType.Polyculture) : 0;
        return 5f * Mathf.Pow(2f, level);
    }

    /// <summary>
    /// Exchanges the plant objects in two orthogonally-adjacent tiles. Unlike
    /// movement, crop adjacency never wraps around the farm edge: a sorting
    /// script must deliberately handle its boundaries.
    /// </summary>
    public bool TrySwapPlants(Vector2Int source, Direction direction)
    {
        MazeManager maze = GameManager.Instance != null ? GameManager.Instance.mazeManager : null;
        if (maze != null && maze.IsActive) return false;

        Vector2Int target = source + DirectionOffset(direction);
        GridTile sourceTile = GetTile(source);
        GridTile targetTile = GetTile(target);
        if (sourceTile == null || targetTile == null) return false;

        PlantBase sourcePlant = sourceTile.Plant;
        PlantBase targetPlant = targetTile.Plant;
        sourceTile.Plant = targetPlant;
        targetTile.Plant = sourcePlant;

        if (sourcePlant != null) sourcePlant.SetPosition(target.x, target.y);
        if (targetPlant != null) targetPlant.SetPosition(source.x, source.y);

        DestroyPlantVisual(source.x, source.y);
        DestroyPlantVisual(target.x, target.y);
        if (sourceTile.Plant != null)
            SpawnPlantVisual(source.x, source.y, sourceTile.Plant.EntityType);
        if (targetTile.Plant != null)
            SpawnPlantVisual(target.x, target.y, targetTile.Plant.EntityType);

        OnGridChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Harvests one Cactus, plus every connected neighbour that is itself in
    /// sorted order. A sorted cactus has no smaller North/East cactus and no
    /// larger South/West cactus; incomplete Cacti prevent spread through
    /// their tile. The combined yield is groupSize squared.
    /// </summary>
    private List<ItemStack> HarvestCactusAt(Vector2Int source)
    {
        var harvested = new HashSet<Vector2Int>();
        if (IsCactusSortedAt(source))
            CollectSortedCacti(source, harvested);
        else
            harvested.Add(source);

        foreach (Vector2Int position in harvested)
        {
            GridTile tile = GetTile(position);
            if (tile == null) continue;
            tile.Plant = null;
            DestroyPlantVisual(position.x, position.y);
        }

        int count = harvested.Count;
        return new List<ItemStack>
        {
            new ItemStack(ItemType.Cactus, count * count * CactusPlant.YieldLevel)
        };
    }

    /// <summary>
    /// The Sunflower field rewards harvesting a living mature flower with the
    /// largest Petal count when the farm holds at least ten Sunflowers. A
    /// smaller harvest consumes the bonus for the following Sunflower action,
    /// but never destroys the remaining field.
    /// </summary>
    private List<ItemStack> HarvestSunflowerAt(Vector2Int source)
    {
        SunflowerPlant harvested = GetTile(source)?.Plant as SunflowerPlant;
        int sunflowerCount = 0;
        int highestPetals = 0;
        for (int x = 0; x < WorldSize; x++)
        {
            for (int y = 0; y < WorldSize; y++)
            {
                SunflowerPlant sunflower = GetTile(x, y)?.Plant as SunflowerPlant;
                if (sunflower == null) continue;
                sunflowerCount++;
                highestPetals = Mathf.Max(highestPetals, sunflower.Petals);
            }
        }

        bool isLargest = harvested != null && harvested.Petals == highestPetals;
        bool getsBonus = sunflowerCount >= 10 && isLargest && !_sunflowerBonusSuppressed;

        // Consume a pre-existing one-harvest lockout, then let a newly-wrong
        // choice schedule the next lockout. Tied maxima are all valid picks.
        _sunflowerBonusSuppressed = !isLargest;

        GridTile tile = GetTile(source);
        tile.Plant = null;
        DestroyPlantVisual(source.x, source.y);
        return new List<ItemStack>
        {
            new ItemStack(ItemType.Power, getsBonus ? 8 : 1)
        };
    }

    /// <summary>Restores the one-step Sunflower bonus lockout from a save.</summary>
    public void RestoreSunflowerBonusSuppressed(bool suppressed)
        => _sunflowerBonusSuppressed = suppressed;

    /// <summary>
    /// Harvests the largest fully-grown, live Pumpkin square that contains
    /// the source tile. Pumpkin scaling is cubic through 5x5, then quadratic
    /// to keep very large farms valuable without runaway late-game output.
    /// </summary>
    private List<ItemStack> HarvestPumpkinAt(Vector2Int source)
    {
        List<Vector2Int> square = FindLargestPumpkinSquare(source);
        int size = Mathf.RoundToInt(Mathf.Sqrt(square.Count));

        foreach (Vector2Int position in square)
        {
            GridTile tile = GetTile(position);
            if (tile == null) continue;
            tile.Plant = null;
            DestroyPlantVisual(position.x, position.y);
        }

        int yield = size <= 5 ? size * size * size : size * size * 6;
        return new List<ItemStack>
        {
            new ItemStack(ItemType.Pumpkin, yield * PumpkinPlant.YieldLevel)
        };
    }

    private List<Vector2Int> FindLargestPumpkinSquare(Vector2Int source)
    {
        for (int size = WorldSize; size >= 1; size--)
        {
            int firstX = Mathf.Max(0, source.x - size + 1);
            int lastX = Mathf.Min(source.x, WorldSize - size);
            int firstY = Mathf.Max(0, source.y - size + 1);
            int lastY = Mathf.Min(source.y, WorldSize - size);

            for (int originX = firstX; originX <= lastX; originX++)
            {
                for (int originY = firstY; originY <= lastY; originY++)
                {
                    var square = new List<Vector2Int>(size * size);
                    bool complete = true;
                    for (int x = originX; x < originX + size && complete; x++)
                    {
                        for (int y = originY; y < originY + size; y++)
                        {
                            if (!IsReadyPumpkinAt(x, y))
                            {
                                complete = false;
                                break;
                            }
                            square.Add(new Vector2Int(x, y));
                        }
                    }
                    if (complete) return square;
                }
            }
        }

        return new List<Vector2Int>();
    }

    private bool IsReadyPumpkinAt(int x, int y)
    {
        PumpkinPlant pumpkin = GetTile(x, y)?.Plant as PumpkinPlant;
        return pumpkin != null && pumpkin.IsFullyGrown && !pumpkin.IsDead;
    }

    private void CollectSortedCacti(Vector2Int start, HashSet<Vector2Int> harvested)
    {
        var pending = new Queue<Vector2Int>();
        pending.Enqueue(start);

        while (pending.Count > 0)
        {
            Vector2Int current = pending.Dequeue();
            if (!harvested.Add(current)) continue;

            foreach (Direction direction in CardinalDirections)
            {
                Vector2Int neighbour = current + DirectionOffset(direction);
                if (!IsCactusSortedAt(neighbour) || harvested.Contains(neighbour)) continue;
                pending.Enqueue(neighbour);
            }
        }
    }

    private bool IsCactusSortedAt(Vector2Int position)
    {
        CactusPlant cactus = GetTile(position)?.Plant as CactusPlant;
        if (cactus == null || !cactus.IsFullyGrown) return false;

        foreach (Direction direction in CardinalDirections)
        {
            CactusPlant neighbour = GetTile(position + DirectionOffset(direction))?.Plant as CactusPlant;
            if (neighbour == null) continue;
            if (!neighbour.IsFullyGrown) return false;

            bool mustBeLarger = direction == Direction.North || direction == Direction.East;
            if (mustBeLarger && neighbour.Size < cactus.Size) return false;
            if (!mustBeLarger && neighbour.Size > cactus.Size) return false;
        }

        return true;
    }

    private static readonly Direction[] CardinalDirections =
    {
        Direction.North, Direction.East, Direction.South, Direction.West
    };

    private static Vector2Int DirectionOffset(Direction direction)
    {
        switch (direction)
        {
            case Direction.North: return Vector2Int.up;
            case Direction.South: return Vector2Int.down;
            case Direction.East: return Vector2Int.right;
            default: return Vector2Int.left;
        }
    }

    // Tạo hình 3D cho cây (PlantVisualizer) làm con của tile tương ứng.
    private void SpawnPlantVisual(int x, int y, EntityType entity)
    {
        Vector2Int key = new Vector2Int(x, y);
        GameObject tileGO;
        if (_tileObjects.TryGetValue(key, out tileGO) && tileGO != null)
            _plantVisuals[key] = PlantVisualizer.CreateVisual(entity, tileGO.transform);
    }

    /// <summary>
    /// Public wrapper cho SaveSystem gọi khi restore cây từ file save -
    /// SaveSystem gán tile.Plant trực tiếp (không qua PlantAt), nên cần
    /// gọi hàm này riêng để cây có hình 3D thay vì chỉ đổi màu ô.
    /// </summary>
    public void SpawnPlantVisualPublic(int x, int y, EntityType entity)
        => SpawnPlantVisual(x, y, entity);

    private void DestroyPlantVisual(int x, int y)
    {
        Vector2Int key = new Vector2Int(x, y);
        GameObject visual;
        if (_plantVisuals.TryGetValue(key, out visual) && visual != null)
            SafeDestroy(visual);
        _plantVisuals.Remove(key);
    }

    public void WaterAt(int x, int y, float amount = 0.25f)
        => GetTile(x, y)?.AddWater(amount);

    // ── Update loop ───────────────────────────────────────────
    private float _colorTick = 0f;

    private void Update()
    {
        // A maze replaces the farm with static walls and a treasure. Do not
        // let the normal spontaneous-grass loop repopulate cells underneath it.
        if (GameManager.Instance != null && GameManager.Instance.mazeManager != null &&
            GameManager.Instance.mazeManager.IsActive)
            return;

        float dt = Time.deltaTime;
        for (int x = 0; x < WorldSize; x++)
            for (int y = 0; y < WorldSize; y++)
            {
                GridTile t = _tiles[x, y];
                t.TickWater(dt);
                if (t.HasPlant)
                {
                    t.Plant.Grow(dt, t.WaterLevel);

                    // Cập nhật hình 3D theo trạng thái lớn/Petals/Size/IsDead
                    Vector2Int key = new Vector2Int(x, y);
                    GameObject visual;
                    if (_plantVisuals.TryGetValue(key, out visual))
                        PlantVisualizer.UpdateVisual(visual, t.Plant);
                }
                else if (t.GroundType == GroundType.Grassland
                         && UnityEngine.Random.value < 0.003f * dt)
                {
                    t.Plant = PlantFactory.Create(EntityType.Grass);
                    // Cỏ tự mọc cũng cần hình 3D, không chỉ cây do plant() trồng
                    SpawnPlantVisual(x, y, EntityType.Grass);
                }
            }

        _colorTick += dt;
        if (_colorTick >= 0.08f) { _colorTick = 0f; RefreshAllColors(); }
    }

    // ── Visuals ───────────────────────────────────────────────
    private void RebuildVisuals()
    {
        foreach (GameObject go in _tileObjects.Values) if (go) SafeDestroy(go);
        _tileObjects.Clear();
        // Visual cây (con của tile) đã bị Destroy cùng tile cha ở trên -
        // chỉ cần dọn dictionary để tránh giữ tham chiếu đã hủy.
        _plantVisuals.Clear();
        for (int x = 0; x < WorldSize; x++)
            for (int y = 0; y < WorldSize; y++)
                SpawnTile(x, y);
    }

    private void SpawnTile(int x, int y)
    {
        GridTile t = _tiles[x, y];
        GameObject pre = t.GroundType == GroundType.Soil ? soilTilePrefab : grassTilePrefab;

        GameObject go;
        if (pre != null)
            go = Instantiate(pre, new Vector3(x, 0, y), Quaternion.identity, transform);
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetPositionAndRotation(new Vector3(x, 0, y), Quaternion.identity);
            go.transform.localScale = new Vector3(0.92f, 0.12f, 0.92f);
            go.transform.SetParent(transform);
            SafeDestroy(go.GetComponent<BoxCollider>());
        }
        go.name = "T_" + x + "_" + y;
        _tileObjects[new Vector2Int(x, y)] = go;
        ApplyColor(go, TileColor(t, x, y));
    }

    private static void SafeDestroy(UnityEngine.Object target)
    {
        if (target == null) return;
        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }

    private void RefreshAllColors()
    {
        for (int x = 0; x < WorldSize; x++)
            for (int y = 0; y < WorldSize; y++)
            {
                Vector2Int key = new Vector2Int(x, y);
                GameObject go;
                if (_tileObjects.TryGetValue(key, out go) && go)
                    ApplyColor(go, TileColor(_tiles[x, y], x, y));
            }
    }

    private static void ApplyColor(GameObject go, Color c)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r == null) return;
        if (_tileColorBlock == null) _tileColorBlock = new MaterialPropertyBlock();
        _tileColorBlock.Clear();
        _tileColorBlock.SetColor(BaseColorId, c);
        _tileColorBlock.SetColor(ColorId, c);
        r.SetPropertyBlock(_tileColorBlock);
    }

    // ── Màu tile ──────────────────────────────────────────────
    private static Color TileColor(GridTile t, int x, int y)
    {
        bool even = (x + y) % 2 == 0;   // checkerboard

        if (!t.HasPlant)
        {
            if (t.GroundType == GroundType.Soil)
                return even ? C_SOIL_A : C_SOIL_B;
            else
                return even ? C_GRASS_A : C_GRASS_B;
        }

        PlantBase plant = t.Plant;

        // Dead pumpkin
        PumpkinPlant pumpkin = plant as PumpkinPlant;
        if (pumpkin != null && pumpkin.IsDead)
            return C_DEAD;

        // Đang lớn: lerp từ đất → màu harvest
        if (!plant.IsFullyGrown)
        {
            Color ground = t.GroundType == GroundType.Soil
                ? (even ? C_SOIL_A : C_SOIL_B)
                : (even ? C_GRASS_A : C_GRASS_B);
            return Color.Lerp(ground, ReadyColor(plant.EntityType), plant.GrowProgress);
        }

        // Harvest ready: màu rõ, KHÔNG checkerboard → nổi bật
        return ReadyColor(plant.EntityType);
    }

    private static Color ReadyColor(EntityType e)
    {
        switch (e)
        {
            case EntityType.Grass: return C_GRASS_RDY;
            case EntityType.Bush:
            case EntityType.Tree: return C_TREE_RDY;
            case EntityType.Carrot: return C_CARROT;
            case EntityType.Sunflower: return C_SUNFLOWER;
            case EntityType.Pumpkin: return C_PUMPKIN;
            case EntityType.Cactus: return C_CACTUS;
            default: return Color.white;
        }
    }
}

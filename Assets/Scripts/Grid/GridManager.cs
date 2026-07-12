// GridManager.cs  –  Quản lý lưới + hiển thị màu tile rõ hơn
// FIX: checkerboard effect để phân biệt ô, màu harvest-ready sáng rõ hơn
using System;
using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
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
        _tiles = new GridTile[size, size];
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
                _tiles[x, y] = new GridTile(x, y);
        RebuildVisuals();
    }

    public void Resize(int newSize)
    {
        var nt = new GridTile[newSize, newSize];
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

    // ── Actions ───────────────────────────────────────────────

    /// <summary>
    /// Till 1 chiều: Grassland → Soil. Gọi từ Drone.DoTill().
    /// FIX: bản cũ toggle 2 chiều → script vô tình untill khi gọi lặp.
    /// </summary>
    public void TillToSoil(int x, int y)
    {
        var t = GetTile(x, y); if (t == null) return;
        if (t.GroundType == GroundType.Grassland)
            t.GroundType = GroundType.Soil;
    }

    /// <summary>Toggle (giữ lại để tương thích nếu có code khác dùng).</summary>
    public void Till(int x, int y)
    {
        var t = GetTile(x, y); if (t == null) return;
        t.GroundType = t.GroundType == GroundType.Grassland ? GroundType.Soil : GroundType.Grassland;
    }

    public bool PlantAt(int x, int y, EntityType entity)
    {
        var t = GetTile(x, y);
        if (t == null || t.HasPlant) return false;
        var plant = PlantFactory.Create(entity);
        if (plant == null || !plant.CanGrowOn(t.GroundType)) return false;
        t.Plant = plant;
        plant.SetPosition(x, y);

        SpawnPlantVisual(x, y, entity);
        return true;
    }

    public List<ItemStack> HarvestAt(int x, int y)
    {
        var t = GetTile(x, y);
        if (t == null || !t.HasPlant || !t.Plant.CanHarvest) return null;
        var drops = t.Plant.Harvest();
        t.Plant = null;

        DestroyPlantVisual(x, y);
        return drops;
    }

    // Tạo hình 3D cho cây (PlantVisualizer) làm con của tile tương ứng.
    private void SpawnPlantVisual(int x, int y, EntityType entity)
    {
        var key = new Vector2Int(x, y);
        if (_tileObjects.TryGetValue(key, out var tileGO) && tileGO != null)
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
        var key = new Vector2Int(x, y);
        if (_plantVisuals.TryGetValue(key, out var visual) && visual != null)
            Destroy(visual);
        _plantVisuals.Remove(key);
    }

    public void WaterAt(int x, int y, float amount = 0.5f)
        => GetTile(x, y)?.AddWater(amount);

    // ── Update loop ───────────────────────────────────────────
    private float _colorTick = 0f;

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int x = 0; x < WorldSize; x++)
            for (int y = 0; y < WorldSize; y++)
            {
                var t = _tiles[x, y];
                t.TickWater(dt);
                if (t.HasPlant)
                {
                    t.Plant.Grow(dt, t.WaterLevel);

                    // Cập nhật hình 3D theo trạng thái lớn/Petals/Size/IsDead
                    var key = new Vector2Int(x, y);
                    if (_plantVisuals.TryGetValue(key, out var visual))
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
        foreach (var go in _tileObjects.Values) if (go) Destroy(go);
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
        var t = _tiles[x, y];
        var pre = t.GroundType == GroundType.Soil ? soilTilePrefab : grassTilePrefab;

        GameObject go;
        if (pre != null)
            go = Instantiate(pre, new Vector3(x, 0, y), Quaternion.identity, transform);
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetPositionAndRotation(new Vector3(x, 0, y), Quaternion.identity);
            go.transform.localScale = new Vector3(0.92f, 0.12f, 0.92f);
            go.transform.SetParent(transform);
            Destroy(go.GetComponent<BoxCollider>());
        }
        go.name = "T_" + x + "_" + y;
        _tileObjects[new Vector2Int(x, y)] = go;
        ApplyColor(go, TileColor(t, x, y));
    }

    private void RefreshAllColors()
    {
        for (int x = 0; x < WorldSize; x++)
            for (int y = 0; y < WorldSize; y++)
            {
                var key = new Vector2Int(x, y);
                if (_tileObjects.TryGetValue(key, out var go) && go)
                    ApplyColor(go, TileColor(_tiles[x, y], x, y));
            }
    }

    private static void ApplyColor(GameObject go, Color c)
    {
        var r = go.GetComponent<Renderer>();
        if (r != null) r.material.color = c;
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

        var plant = t.Plant;

        // Dead pumpkin
        if (plant is PumpkinPlant pp && pp.IsDead)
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
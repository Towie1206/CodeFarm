// ═══════════════════════════════════════════════════════════════
// Drone.cs  –  Mọi hành động của drone
// CHANGES:
//   - DoPlant: check IsPlantUnlocked trước khi trồng
//   - Thêm IsPlantUnlocked() helper
//   - DoTill: FIX chỉ till 1 chiều (Grassland → Soil)
// ═══════════════════════════════════════════════════════════════
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Drone : MonoBehaviour
{
    // ── State ────────────────────────────────────────────────────
    public Vector2Int Position { get; private set; }

    private GridManager _grid;
    private InventorySystem _inv;
    private Transform _rotorGroup;   // xoay lien tuc de tao cam giac lo lung

    [Header("Speed & Animation")]
    [Tooltip("Thời gian (giây) để thực hiện 1 action")]
    public float actionDuration = 0.2f;

    // ── Init ─────────────────────────────────────────────────────
    public void Initialize(GridManager grid)
    {
        _grid = grid;
        _inv = GameManager.Instance.inventory;
        Position = Vector2Int.zero;
        SyncVisualPosition();

        // Xay hinh 3D "drone" (than + canh tay/rotor + mui chi huong)
        // thay vi 1 qua cau vang tron nhu truoc.
        _rotorGroup = DroneVisualizer.Build(transform);
    }

    public void RestorePosition(Vector2Int pos)
    {
        Position = pos;
        SyncVisualPosition();
    }

    public void ResetPosition()
    {
        Position = Vector2Int.zero;
        SyncVisualPosition();
    }

    // ─────────────────────────────────────────────────────────────
    #region Script API – Coroutines

    // ── move(dir) ────────────────────────────────────────────────
    public IEnumerator DoMove(Direction dir)
    {
        int ws = _grid.WorldSize;
        var off = DirToOffset(dir);
        int nx = ((Position.x + off.x) % ws + ws) % ws;
        int ny = ((Position.y + off.y) % ws + ws) % ws;
        Position = new Vector2Int(nx, ny);

        Vector3 target = GridToWorld(Position);

        // Xoay drone huong ve phia di chuyen - mui do (DroneNose) se tu
        // chi dung huong dang bay toi, khong can logic rieng cho mui.
        Quaternion targetRot = Quaternion.LookRotation(new Vector3(off.x, 0, off.y));

        yield return TweenTo(target, targetRot);
    }

    // ── harvest() ────────────────────────────────────────────────
    public IEnumerator DoHarvest()
    {
        // Phai lay entityType TRUOC khi harvest vi sau harvest cay bien mat
        var tile = _grid.GetTile(Position);
        var entityType = tile?.EntityType ?? EntityType.None;

        var drops = _grid.HarvestAt(Position.x, Position.y);
        if (drops != null && drops.Count > 0)
        {
            foreach (var d in drops)
                _inv.Add(d.item, d.amount);

            SoundManager.Instance.PlayHarvest();
            // Bao LevelManager de tick objective HarvestCount / PlantTypes (neu co)
            LevelManager.Instance?.NotifyHarvest(entityType);
        }

        yield return new WaitForSeconds(actionDuration);
    }

    // ── plant(entity) ────────────────────────────────────────────
    // FIX: check unlock trước khi cho phép trồng
    public IEnumerator DoPlant(EntityType entity)
    {
        if (!IsPlantUnlocked(entity))
        {
            // Chưa unlock → không làm gì, chỉ tốn thời gian
            Debug.Log($"[Plant] {entity} chưa được mở khóa! Vào Research để unlock.");
            yield return new WaitForSeconds(actionDuration);
            yield break;
        }

        var prototype = PlantFactory.Create(entity);
        if (prototype != null)
        {
            var cost = prototype.GetCost();
            if (_inv.HasEnough(cost))
            {
                if (_grid.PlantAt(Position.x, Position.y, entity))
                {
                    _inv.SpendAll(cost);
                    SoundManager.Instance.PlayPlant();
                }
                else
                    Debug.Log($"[Plant] Không thể trồng {entity} ở ({Position.x},{Position.y}).");
            }
            else
            {
                Debug.Log($"[Plant] Không đủ nguyên liệu để trồng {entity}.");
            }
        }

        yield return new WaitForSeconds(actionDuration);
    }

    // ── till() ───────────────────────────────────────────────────
    // FIX: chỉ till 1 chiều (Grassland → Soil), không untill
    public IEnumerator DoTill()
    {
        var tile = _grid.GetTile(Position);
        if (tile != null && tile.GroundType == GroundType.Grassland)
            _grid.TillToSoil(Position.x, Position.y);
        yield return new WaitForSeconds(actionDuration);
    }

    // ── use_item(item, n) ────────────────────────────────────────
    public IEnumerator DoUseItem(ItemType item, int n = 1)
    {
        for (int i = 0; i < n; i++)
        {
            var tile = _grid.GetTile(Position);
            if (tile == null) break;

            switch (item)
            {
                case ItemType.Water:
                    if (_inv.Spend(ItemType.Water, 1)) tile.AddWater(0.5f);
                    break;
                case ItemType.Fertilizer:
                    if (_inv.Spend(ItemType.Fertilizer, 1) && tile.HasPlant)
                        tile.Plant.ApplyFertilizer(2f);
                    break;
            }
        }
        yield return new WaitForSeconds(actionDuration);
    }

    // ── clear() ──────────────────────────────────────────────────
    public IEnumerator DoClear()
    {
        GameManager.Instance.ClearFarm();
        yield return new WaitForSeconds(actionDuration);
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Script API – Instant (không cần coroutine)

    public bool CanHarvest() => _grid.GetTile(Position)?.Plant?.CanHarvest ?? false;
    public bool CanMove(Direction dir) => true;
    public EntityType GetEntityType() => _grid.GetTile(Position)?.EntityType ?? EntityType.None;
    public GroundType GetGroundType() => _grid.GetTile(Position)?.GroundType ?? GroundType.Grassland;
    public float GetWater() => _grid.GetTile(Position)?.WaterLevel ?? 0f;
    public int GetPosX() => Position.x;
    public int GetPosY() => Position.y;
    public int GetWorldSize() => _grid.WorldSize;
    public float NumItems(ItemType t) => _inv.Get(t);
    public int NumUnlocked(UnlockType t) => GameManager.Instance.unlocks.NumUnlocked(t);

    public float Measure()
    {
        var plant = _grid.GetTile(Position)?.Plant;
        return plant switch
        {
            CactusPlant c => c.Size,
            SunflowerPlant s => s.Petals,
            _ => -1f
        };
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Unlock helpers

    /// <summary>Kiểm tra xem entity có cần unlock không, và đã unlock chưa.</summary>
    private static bool IsPlantUnlocked(EntityType entity)
    {
        var u = GameManager.Instance.unlocks;
        return entity switch
        {
            EntityType.Grass => true,   // Grass luôn available
            EntityType.Bush => true,   // Bush luôn available
            EntityType.Tree => true,   // Tree luôn available (Trees unlock = tăng yield)
            EntityType.Carrot => u.IsUnlocked(UnlockType.Carrots),
            EntityType.Sunflower => u.IsUnlocked(UnlockType.Sunflowers),
            EntityType.Pumpkin => u.IsUnlocked(UnlockType.Pumpkins),
            EntityType.Cactus => u.IsUnlocked(UnlockType.Cactus),
            _ => false
        };
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Speed upgrade

    public void ApplySpeedUpgrade(int level)
    {
        // Mỗi level giảm 20% actionDuration (min 0.02s)
        actionDuration = Mathf.Max(0.02f, 0.2f * Mathf.Pow(0.8f, level - 1));
        Debug.Log($"[Speed] Level {level} → actionDuration = {actionDuration:F3}s");
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Helpers

    private static Vector2Int DirToOffset(Direction d) => d switch
    {
        Direction.North => new Vector2Int(0, 1),
        Direction.South => new Vector2Int(0, -1),
        Direction.East => new Vector2Int(1, 0),
        Direction.West => new Vector2Int(-1, 0),
        _ => Vector2Int.zero
    };

    private static Vector3 GridToWorld(Vector2Int p) => new Vector3(p.x, 1.1f, p.y);

    private void SyncVisualPosition() => transform.position = GridToWorld(Position);

    private IEnumerator TweenTo(Vector3 target, Quaternion targetRot)
    {
        Vector3 start = transform.position;
        Quaternion startRot = transform.rotation;
        float elapsed = 0f;

        while (elapsed < actionDuration)
        {
            float t = elapsed / actionDuration;
            transform.position = Vector3.Lerp(start, target, t);
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = target;
        transform.rotation = targetRot;
    }

    // Rotor quay lien tuc bat ke dang di chuyen hay dung yen - tao cam
    // giac dang lo lung thay vi vat the chet.
    private void Update()
    {
        if (_rotorGroup != null)
            _rotorGroup.Rotate(Vector3.up, 360f * Time.deltaTime, Space.Self);
    }

    #endregion
}
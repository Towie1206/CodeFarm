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
    /// <summary>One Power automatically accelerates thirty timed actions.</summary>
    public const int ActionsPerPower = 30;

    // ── State ────────────────────────────────────────────────────
    public Vector2Int Position { get; private set; }
    /// <summary>Stable zero-based ID assigned by DroneManager (primary = 0).</summary>
    public int DroneId { get; private set; }

    private GridManager _grid;
    private InventorySystem _inv;
    private Transform _rotorGroup;   // xoay lien tuc de tao cam giac lo lung
    private int _actionsSincePowerSpend;
    private Coroutine _failurePulse;
    private Vector3 _restLocalScale = Vector3.one;

    [Header("Speed & Animation")]
    [Tooltip("Thời gian (giây) để thực hiện 1 action")]
    public float actionDuration = 0.2f;

    /// <summary>True while shared inventory has Power to automatically spend.</summary>
    public bool IsPowerBoostActive => _inv != null && _inv.HasEnough(ItemType.Power, 1f);

    /// <summary>How many timed actions this Drone can take before its next Power spend.</summary>
    public int ActionsUntilPowerSpend => IsPowerBoostActive
        ? ActionsPerPower - _actionsSincePowerSpend
        : 0;

    /// <summary>The duration a newly-started timed action will use.</summary>
    public float CurrentActionDuration => actionDuration * (IsPowerBoostActive ? 0.5f : 1f);

    // ── Init ─────────────────────────────────────────────────────
    public void Initialize(GridManager grid, int droneId = 0)
    {
        _grid = grid;
        _inv = GameManager.Instance.inventory;
        DroneId = Mathf.Max(0, droneId);
        _restLocalScale = transform.localScale;
        Position = Vector2Int.zero;
        SyncVisualPosition();

        // Xay hinh 3D "drone" (than + canh tay/rotor + mui chi huong)
        // thay vi 1 qua cau vang tron nhu truoc.
        _rotorGroup = transform.Find("RotorGroup");
        if (_rotorGroup == null)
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
        float duration = BeginTimedAction();
        DinosaurManager dinosaur = GameManager.Instance != null ? GameManager.Instance.dinosaurManager : null;
        if (dinosaur != null && dinosaur.IsEquippedBy(this))
            duration = dinosaur.GetMoveDuration(duration);
        int ws = _grid.WorldSize;
        Vector2Int off = DirToOffset(dir);
        bool inMaze = GameManager.Instance != null && GameManager.Instance.mazeManager != null &&
            GameManager.Instance.mazeManager.IsActive;

        if (!_grid.CanMove(Position, dir))
        {
            // Blocked maze movement still consumes one normal action, but the
            // Drone never wraps through a boundary or hedge.
            SignalFailure();
            yield return new WaitForSeconds(duration);
            yield break;
        }

        // off luôn là vector đơn vị (1 trục thay đổi 1 ô) nên chỉ cần so
        // trực tiếp với biên trước khi wrap để biết có "đi vòng qua mép"
        // thế giới hay không - dùng để phát âm thanh edgewrap riêng.
        int rawX = Position.x + off.x;
        int rawY = Position.y + off.y;
        bool wrapped = !inMaze && (rawX < 0 || rawX >= ws || rawY < 0 || rawY >= ws);

        int nx = inMaze ? rawX : ((rawX % ws) + ws) % ws;
        int ny = inMaze ? rawY : ((rawY % ws) + ws) % ws;
        Vector2Int nextPosition = new Vector2Int(nx, ny);
        if (dinosaur != null && !dinosaur.CanEnterTile(this, Position, nextPosition))
        {
            SignalFailure();
            yield return new WaitForSeconds(duration);
            yield break;
        }

        Vector2Int previousPosition = Position;
        Position = nextPosition;
        dinosaur?.CompleteMove(this, previousPosition);
        LevelManager.Instance?.NotifyMove(dir, Position);

        if (wrapped) SoundManager.Instance.PlayEdgeWrap();
        else SoundManager.Instance.PlayMove();

        Vector3 target = GridToWorld(Position);

        // Xoay drone huong ve phia di chuyen - mui do (DroneNose) se tu
        // chi dung huong dang bay toi, khong can logic rieng cho mui.
        Quaternion targetRot = Quaternion.LookRotation(new Vector3(off.x, 0, off.y));

        yield return TweenTo(target, targetRot, duration);
    }

    // ── harvest() ────────────────────────────────────────────────
    public IEnumerator DoHarvest()
    {
        float duration = BeginTimedAction();
        MazeManager maze = GameManager.Instance != null ? GameManager.Instance.mazeManager : null;
        if (maze != null && maze.TryHarvest(Position, out List<ItemStack> mazeDrops))
        {
            if (maze.IsCampaignChallenge)
            {
                // Campaign maze completion is driven by reaching the chest
                // with move(), not by consuming it. Keep the fixed layout in
                // place so exploratory harvest() calls cannot ruin the lesson.
                if (maze.GetEntityAt(Position) == EntityType.Treasure)
                    SoundManager.Instance.PlayClick();
                else
                    SignalFailure();
                yield return new WaitForSeconds(duration);
                yield break;
            }

            if (mazeDrops != null && mazeDrops.Count > 0)
            {
                foreach (ItemStack drop in mazeDrops)
                    _inv.Add(drop.item, drop.amount);
                GameManager.Instance.RecordHarvest(EntityType.Treasure, mazeDrops);
                SoundManager.Instance.PlayHarvest();
                LevelManager.Instance?.NotifyHarvest(EntityType.Treasure);
                Debug.Log("[Maze] Treasure found.");
            }
            else
            {
                Debug.Log("[Maze] Harvested before reaching the treasure; maze cleared without reward.");
                SignalFailure();
            }

            yield return new WaitForSeconds(duration);
            yield break;
        }

        // Phai lay entityType TRUOC khi harvest vi sau harvest cay bien mat
        GridTile tile = _grid.GetTile(Position);
        EntityType entityType = tile != null ? tile.EntityType : EntityType.None;

        List<ItemStack> drops = _grid.HarvestAt(Position.x, Position.y);
        if (drops != null && drops.Count > 0)
        {
            foreach (ItemStack d in drops)
                _inv.Add(d.item, d.amount);

            // Farm Stats must observe the actual harvest drops here rather
            // than Inventory.OnItemChanged: loading a save, buying Research,
            // and planting also change inventory but are not farm output.
            GameManager.Instance.RecordHarvest(entityType, drops);
            SoundManager.Instance.PlayHarvest();
            // Bao LevelManager de tick objective HarvestCount / PlantTypes (neu co)
            LevelManager.Instance?.NotifyHarvest(entityType);
        }
        else
        {
            SignalFailure();
        }

        yield return new WaitForSeconds(duration);
    }

    // ── plant(entity) ────────────────────────────────────────────
    // FIX: check unlock trước khi cho phép trồng
    public IEnumerator DoPlant(EntityType entity)
    {
        float duration = BeginTimedAction();
        if (!IsPlantUnlocked(entity))
        {
            // Chưa unlock → không làm gì, chỉ tốn thời gian
            Debug.Log($"[Plant] {entity} chưa được mở khóa! Vào Research để unlock.");
            SignalFailure();
            yield return new WaitForSeconds(duration);
            yield break;
        }

        PlantBase prototype = PlantFactory.Create(entity);
        if (prototype != null)
        {
            List<ItemStack> cost = prototype.GetCost();
            if (_inv.HasEnough(cost))
            {
                if (_grid.PlantAt(Position.x, Position.y, entity))
                {
                    _inv.SpendAll(cost);
                    SoundManager.Instance.PlayPlant();
                }
                else
                {
                    Debug.Log($"[Plant] Không thể trồng {entity} ở ({Position.x},{Position.y}).");
                    SignalFailure();
                }
            }
            else
            {
                Debug.Log($"[Plant] Không đủ nguyên liệu để trồng {entity}.");
                SignalFailure();
            }
        }
        else
        {
            SignalFailure();
        }

        yield return new WaitForSeconds(duration);
    }

    // ── till() ───────────────────────────────────────────────────
    // FIX: chỉ till 1 chiều (Grassland → Soil), không untill
    public IEnumerator DoTill()
    {
        float duration = BeginTimedAction();
        GridTile tile = _grid.GetTile(Position);
        if (tile != null && tile.GroundType == GroundType.Grassland)
        {
            _grid.TillToSoil(Position.x, Position.y);
            SoundManager.Instance.PlayClick();
        }
        else
        {
            SignalFailure();
        }
        yield return new WaitForSeconds(duration);
    }

    // ── swap(dir) ────────────────────────────────────────────────
    // The Cactus Research unlock turns the farm into a sortable 2D array.
    // Crop swapping intentionally does not wrap at the edge, even though the
    // Drone itself normally can move around a farm boundary.
    public IEnumerator DoSwap(Direction direction)
    {
        float duration = BeginTimedAction();
        UnlockSystem unlocks = GameManager.Instance != null ? GameManager.Instance.unlocks : null;
        bool swapped = unlocks != null && unlocks.IsUnlocked(UnlockType.Cactus) &&
            _grid.TrySwapPlants(Position, direction);
        if (swapped) SoundManager.Instance.PlayClick();
        else SignalFailure();

        yield return new WaitForSeconds(duration);
    }

    // ── use_item(item, n) ────────────────────────────────────────
    public IEnumerator DoUseItem(ItemType item, int n = 1)
    {
        float duration = BeginTimedAction();
        bool used = false;
        for (int i = 0; i < n; i++)
        {
            GridTile tile = _grid.GetTile(Position);
            if (tile == null) break;

            switch (item)
            {
                case ItemType.Water:
                    if (IsResourceUnlocked(UnlockType.Watering) &&
                        _inv.Spend(ItemType.Water, 1))
                    {
                        tile.AddWater(0.25f);
                        used = true;
                    }
                    break;
                case ItemType.Fertilizer:
                    if (IsResourceUnlocked(UnlockType.Fertilizer) && tile.HasPlant &&
                        _inv.Spend(ItemType.Fertilizer, 1))
                    {
                        tile.Plant.ApplyFertilizer(2f, tile.WaterLevel);
                        used = true;
                    }
                    break;
                case ItemType.WeirdSubstance:
                    MazeManager maze = GameManager.Instance != null ? GameManager.Instance.mazeManager : null;
                    if (maze != null && n > 0 && maze.CanCreateAt(Position) &&
                        maze.TryGetMazeSize(n, out _) &&
                        _inv.Spend(ItemType.WeirdSubstance, n))
                    {
                        used = maze.TryCreateMaze(Position, n);
                    }
                    else if (maze != null && n > 0 && maze.CanReuseMazeAt(Position, n) &&
                        _inv.Spend(ItemType.WeirdSubstance, n))
                    {
                        used = maze.TryReuseMaze(Position, n);
                    }
                    // WeirdSubstance's second argument is the requested maze
                    // side-length budget, not repeated one-unit applications.
                    i = n;
                    break;
            }
        }
        if (used) SoundManager.Instance.PlayClick();
        else SignalFailure();
        yield return new WaitForSeconds(duration);
    }

    // ── clear() ──────────────────────────────────────────────────
    public IEnumerator DoClear()
    {
        float duration = BeginTimedAction();
        GameManager.Instance.ClearFarm();
        SoundManager.Instance.PlayClick();
        yield return new WaitForSeconds(duration);
    }

    /// <summary>Equips/unequips script-visible hats such as DinosaurHat.</summary>
    public IEnumerator DoChangeHat(HatType hat)
    {
        float duration = BeginTimedAction();
        DinosaurManager dinosaur = GameManager.Instance != null ? GameManager.Instance.dinosaurManager : null;
        List<ItemStack> drops = null;
        bool changed = dinosaur != null && dinosaur.TryChangeHat(this, hat, out drops);
        if (changed && drops != null && drops.Count > 0)
        {
            foreach (ItemStack drop in drops) _inv.Add(drop.item, drop.amount);
            GameManager.Instance.RecordHarvest(EntityType.Apple, drops);
            SoundManager.Instance.PlayHarvest();
        }
        else if (changed)
        {
            SoundManager.Instance.PlayClick();
        }
        else
        {
            SignalFailure();
        }
        yield return new WaitForSeconds(duration);
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Script API – Instant (không cần coroutine)

    public bool CanHarvest()
    {
        MazeManager maze = GameManager.Instance != null ? GameManager.Instance.mazeManager : null;
        return (maze != null && maze.GetEntityAt(Position) == EntityType.Treasure) ||
            _grid.GetTile(Position)?.Plant?.CanHarvest == true;
    }

    public bool CanMove(Direction dir)
    {
        if (!_grid.CanMove(Position, dir)) return false;
        Vector2Int offset = DirToOffset(dir);
        bool inMaze = GameManager.Instance != null && GameManager.Instance.mazeManager != null &&
            GameManager.Instance.mazeManager.IsActive;
        int worldSize = _grid.WorldSize;
        int rawX = Position.x + offset.x;
        int rawY = Position.y + offset.y;
        Vector2Int next = new Vector2Int(
            inMaze ? rawX : ((rawX % worldSize) + worldSize) % worldSize,
            inMaze ? rawY : ((rawY % worldSize) + worldSize) % worldSize);
        DinosaurManager dinosaur = GameManager.Instance != null ? GameManager.Instance.dinosaurManager : null;
        return dinosaur == null || dinosaur.CanEnterTile(this, Position, next);
    }

    public EntityType GetEntityType()
    {
        DinosaurManager dinosaur = GameManager.Instance != null ? GameManager.Instance.dinosaurManager : null;
        EntityType dinosaurEntity = dinosaur != null ? dinosaur.GetEntityAt(Position) : EntityType.None;
        if (dinosaurEntity != EntityType.None) return dinosaurEntity;
        MazeManager maze = GameManager.Instance != null ? GameManager.Instance.mazeManager : null;
        EntityType mazeEntity = maze != null ? maze.GetEntityAt(Position) : EntityType.None;
        if (mazeEntity != EntityType.None) return mazeEntity;

        GridTile tile = _grid.GetTile(Position);
        // A failed Pumpkin needs to be distinguishable from a growing one so
        // an automation can repair it with plant(Pumpkin).
        if (tile?.Plant is PumpkinPlant pumpkin && pumpkin.IsDead)
            return EntityType.DeadPumpkin;
        return tile?.EntityType ?? EntityType.None;
    }
    public GroundType GetGroundType() => _grid.GetTile(Position)?.GroundType ?? GroundType.Grassland;
    public float GetWater() => _grid.GetTile(Position)?.WaterLevel ?? 0f;
    public int GetPosX() => Position.x;
    public int GetPosY() => Position.y;
    public int GetWorldSize() => _grid.WorldSize;
    public float NumItems(ItemType t) => _inv.Get(t);
    public int NumUnlocked(UnlockType t) => GameManager.Instance.unlocks.NumUnlocked(t);
    public int NumDrones() => GameManager.Instance != null && GameManager.Instance.droneManager != null
        ? GameManager.Instance.droneManager.DroneCount
        : 1;

    public List<object> GetCompanion()
    {
        UnlockSystem unlocks = GameManager.Instance != null ? GameManager.Instance.unlocks : null;
        return unlocks != null && unlocks.IsUnlocked(UnlockType.Polyculture)
            ? _grid.GetCompanionAt(Position)
            : null;
    }

    public float? Measure(Direction? direction = null)
    {
        Vector2Int measuredPosition = Position;
        if (direction.HasValue)
        {
            measuredPosition += DirToOffset(direction.Value);
            // Measurements and swaps are deliberately bounded instead of
            // wrapping: grid edges have no neighbour for Cactus sorting.
            if (!_grid.IsInBounds(measuredPosition.x, measuredPosition.y))
                return null;
        }

        PlantBase plant = _grid.GetTile(measuredPosition)?.Plant;

        CactusPlant cactus = plant as CactusPlant;
        if (cactus != null) return cactus.Size;

        SunflowerPlant sunflower = plant as SunflowerPlant;
        if (sunflower != null) return sunflower.Petals;

        return null;
    }

    /// <summary>Treasure's measure() result is a script-friendly [x, y] list.</summary>
    public List<object> GetMazeTreasureDestination()
    {
        if (GameManager.Instance != null && GameManager.Instance.mazeManager != null &&
            GameManager.Instance.mazeManager.GetEntityAt(Position) == EntityType.Treasure &&
            GameManager.Instance.mazeManager.TryGetNextTreasurePosition(out Vector2Int destination))
        {
            return new List<object> { (double)destination.x, (double)destination.y };
        }
        return null;
    }

    /// <summary>Apple's measure() result is a script-friendly [x, y] list.</summary>
    public List<object> GetDinosaurAppleDestination()
    {
        if (GameManager.Instance != null && GameManager.Instance.dinosaurManager != null &&
            GameManager.Instance.dinosaurManager.GetEntityAt(Position) == EntityType.Apple &&
            GameManager.Instance.dinosaurManager.TryGetNextApplePosition(out Vector2Int destination))
        {
            return new List<object> { (double)destination.x, (double)destination.y };
        }
        return null;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Unlock helpers

    /// <summary>Kiểm tra xem entity có cần unlock không, và đã unlock chưa.</summary>
    private static bool IsPlantUnlocked(EntityType entity)
    {
        UnlockSystem u = GameManager.Instance.unlocks;
        switch (entity)
        {
            case EntityType.Grass: return true;   // Grass luôn available
            case EntityType.Bush: return true;   // Bush luôn available
            case EntityType.Tree: return true;   // Tree luôn available (Trees unlock = tăng yield)
            case EntityType.Carrot: return u.IsUnlocked(UnlockType.Carrots);
            case EntityType.Sunflower: return u.IsUnlocked(UnlockType.Sunflowers);
            case EntityType.Pumpkin: return u.IsUnlocked(UnlockType.Pumpkins);
            case EntityType.Cactus: return u.IsUnlocked(UnlockType.Cactus);
            default: return false;
        }
    }

    private static bool IsResourceUnlocked(UnlockType unlock)
    {
        UnlockSystem system = GameManager.Instance != null ? GameManager.Instance.unlocks : null;
        return system != null && system.IsUnlocked(unlock);
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Speed upgrade

    public void ApplySpeedUpgrade(int level)
    {
        // Level zero is the 0.2s baseline. Every purchased tier then reduces
        // that baseline by 20%, so level one has an observable effect.
        int safeLevel = Mathf.Max(0, level);
        actionDuration = Mathf.Max(0.02f, 0.2f * Mathf.Pow(0.8f, safeLevel));
        Debug.Log($"[Speed] Level {level} → actionDuration = {actionDuration:F3}s");
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Helpers

    private static Vector2Int DirToOffset(Direction d)
    {
        switch (d)
        {
            case Direction.North: return new Vector2Int(0, 1);
            case Direction.South: return new Vector2Int(0, -1);
            case Direction.East: return new Vector2Int(1, 0);
            case Direction.West: return new Vector2Int(-1, 0);
            default: return Vector2Int.zero;
        }
    }

    private void SignalFailure()
    {
        SoundManager.Instance.PlayError();
        if (!Application.isPlaying) return;

        if (_failurePulse != null)
        {
            StopCoroutine(_failurePulse);
            transform.localScale = _restLocalScale;
        }
        _failurePulse = StartCoroutine(PulseFailure());
    }

    private IEnumerator PulseFailure()
    {
        const float duration = 0.16f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float phase = elapsed / duration;
            float pulse = 1f - Mathf.Sin(phase * Mathf.PI) * 0.12f;
            transform.localScale = _restLocalScale * pulse;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        transform.localScale = _restLocalScale;
        _failurePulse = null;
    }

    private static Vector3 GridToWorld(Vector2Int p) => new Vector3(p.x, 1.1f, p.y);

    private void SyncVisualPosition() => transform.position = GridToWorld(Position);

    /// <summary>
    /// Resolves automatic Sunflower Power for one game action. The 30th
    /// powered action remains accelerated, then spends one shared Power;
    /// each Drone maintains its own action cadence while drawing from the
    /// common Inventory.
    /// </summary>
    private float BeginTimedAction()
    {
        bool powered = IsPowerBoostActive;
        if (powered)
        {
            _actionsSincePowerSpend++;
            if (_actionsSincePowerSpend >= ActionsPerPower)
            {
                _inv.Spend(ItemType.Power, 1f);
                _actionsSincePowerSpend = 0;
            }
        }

        return actionDuration * (powered ? 0.5f : 1f);
    }

    private IEnumerator TweenTo(Vector3 target, Quaternion targetRot, float duration)
    {
        Vector3 start = transform.position;
        Quaternion startRot = transform.rotation;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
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

// DinosaurManager.cs
// Implements the current Dinosaur Hat loop: an apple-guided snake tail that
// turns into quadratic Bone output when the hat is removed.
using System;
using System.Collections.Generic;
using UnityEngine;

public class DinosaurManager : MonoBehaviour
{
    private const float ApplePumpkinCost = 1f;
    private const float HeavyHatMultiplier = 2f;
    private const float AppleSpeedMultiplier = 0.97f;

    private GridManager _grid;
    private InventorySystem _inventory;
    private Drone _owner;
    private readonly List<Vector2Int> _tail = new List<Vector2Int>();
    private bool _equipped;
    private bool _hasApple;
    private Vector2Int _apple;
    private Vector2Int _nextApple = new Vector2Int(-1, -1);
    private GameObject _visualRoot;
    private GameObject _hatVisual;

    public bool IsEquipped => _equipped;
    public int TailLength => _tail.Count;
    public bool HasApple => _hasApple;
    public Vector2Int ApplePosition => _apple;

    public event Action OnDinosaurChanged;

    public void Initialize(GridManager grid, InventorySystem inventory)
    {
        _grid = grid;
        _inventory = inventory;
    }

    public bool IsEquippedBy(Drone drone) => _equipped && _owner == drone;

    /// <summary>
    /// `change_hat(Hats.DinosaurHat)` starts a tail only after Dinosaurs
    /// Research. An Apple costs one Pumpkin and occupies an otherwise empty
    /// tile as an overlay, leaving normal crop state untouched.
    /// </summary>
    public bool TryChangeHat(Drone drone, HatType hat, out List<ItemStack> drops)
    {
        drops = null;
        if (drone == null) return false;

        if (hat == HatType.DinosaurHat)
        {
            UnlockSystem unlocks = GameManager.Instance != null ? GameManager.Instance.unlocks : null;
            if (unlocks == null || !unlocks.IsUnlocked(UnlockType.Dinosaurs)) return false;
            if (_equipped && _owner != drone) return false;
            if (_equipped) return true;

            _equipped = true;
            _owner = drone;
            _tail.Clear();
            _hasApple = false;
            _nextApple = new Vector2Int(-1, -1);
            TryBuyInitialApple(drone.Position);
            RebuildVisuals();
            OnDinosaurChanged?.Invoke();
            return true;
        }

        if (hat == HatType.None)
        {
            if (!_equipped || _owner != drone) return false;
            if (_tail.Count > 0)
                drops = new List<ItemStack> { new ItemStack(ItemType.Bone, _tail.Count * _tail.Count) };
            ClearRuntimeState();
            OnDinosaurChanged?.Invoke();
            return true;
        }

        return false;
    }

    /// <summary>
    /// The tail behaves like Snake: moving into the segment that is about to
    /// leave is legal, every other tail collision blocks movement. Leaving an
    /// Apple grows the tail because no segment leaves on that step.
    /// </summary>
    public bool CanEnterTile(Drone drone, Vector2Int from, Vector2Int target)
    {
        if (!IsEquippedBy(drone)) return true;
        bool growsThisMove = _hasApple && from == _apple;
        int lastBlockedIndex = growsThisMove ? 0 : 1;
        for (int i = lastBlockedIndex; i < _tail.Count; i++)
            if (_tail[i] == target) return false;
        return true;
    }

    /// <summary>Called only after Drone movement has actually succeeded.</summary>
    public void CompleteMove(Drone drone, Vector2Int previousPosition)
    {
        if (!IsEquippedBy(drone)) return;

        bool collectedApple = _hasApple && previousPosition == _apple;
        if (!collectedApple && _tail.Count > 0)
            _tail.RemoveAt(0);
        _tail.Add(previousPosition);

        if (collectedApple)
        {
            _hasApple = false;
            _nextApple = new Vector2Int(-1, -1);
            TryBuyNextApple(drone.Position);
        }

        RebuildVisuals();
        OnDinosaurChanged?.Invoke();
    }

    /// <summary>
    /// The heavy hat starts at two normal move durations. Each collected Apple
    /// reduces the current movement time by 3%, the same compounding rule as
    /// the reference game's tick calculation.
    /// </summary>
    public float GetMoveDuration(float normalDuration)
    {
        if (!_equipped) return normalDuration;
        float duration = normalDuration * HeavyHatMultiplier;
        for (int i = 0; i < _tail.Count; i++) duration *= AppleSpeedMultiplier;
        return duration;
    }

    public EntityType GetEntityAt(Vector2Int position) =>
        _equipped && _hasApple && position == _apple ? EntityType.Apple : EntityType.None;

    public bool TryGetNextApplePosition(out Vector2Int destination)
    {
        destination = _nextApple;
        return _equipped && _hasApple && IsFreeAppleTile(_nextApple, _owner != null ? _owner.Position : _apple);
    }

    public DinosaurSave CaptureSave()
    {
        if (!_equipped) return null;
        DinosaurSave save = new DinosaurSave
        {
            equipped = true,
            hasApple = _hasApple,
            appleX = _apple.x,
            appleY = _apple.y,
            nextAppleX = _nextApple.x,
            nextAppleY = _nextApple.y,
        };
        foreach (Vector2Int segment in _tail)
            save.tail.Add(new DinosaurTailSave { x = segment.x, y = segment.y });
        return save;
    }

    public void RestoreDinosaur(DinosaurSave save, Drone owner)
    {
        ClearRuntimeState();
        if (save == null || !save.equipped || owner == null || _grid == null) return;

        _equipped = true;
        _owner = owner;
        if (save.tail != null)
        {
            foreach (DinosaurTailSave segment in save.tail)
            {
                Vector2Int position = new Vector2Int(segment.x, segment.y);
                if (_grid.IsInBounds(position.x, position.y) && !_tail.Contains(position))
                    _tail.Add(position);
            }
        }

        _apple = new Vector2Int(save.appleX, save.appleY);
        _hasApple = save.hasApple && IsAppleHost(_apple);
        _nextApple = new Vector2Int(save.nextAppleX, save.nextAppleY);
        if (_hasApple && !IsFreeAppleTile(_nextApple, owner.Position))
            _nextApple = FindAppleCandidate(_apple);
        if (!_hasApple) _nextApple = new Vector2Int(-1, -1);

        RebuildVisuals();
        OnDinosaurChanged?.Invoke();
    }

    /// <summary>clear() and a newly-created Maze reset the temporary tail without reward.</summary>
    public void ClearForFarmReset()
    {
        if (!_equipped) return;
        ClearRuntimeState();
        OnDinosaurChanged?.Invoke();
    }

    private void TryBuyInitialApple(Vector2Int position)
    {
        if (!IsAppleHost(position) || _inventory == null ||
            !_inventory.Spend(ItemType.Pumpkin, ApplePumpkinCost)) return;
        PlaceApple(position, position);
    }

    private void TryBuyNextApple(Vector2Int dronePosition)
    {
        Vector2Int candidate = FindAppleCandidate(dronePosition);
        if (candidate.x < 0 || _inventory == null ||
            !_inventory.Spend(ItemType.Pumpkin, ApplePumpkinCost)) return;
        PlaceApple(candidate, dronePosition);
    }

    private void PlaceApple(Vector2Int position, Vector2Int dronePosition)
    {
        _apple = position;
        _hasApple = true;
        _nextApple = FindAppleCandidate(dronePosition);
    }

    private Vector2Int FindAppleCandidate(Vector2Int excludedPosition)
    {
        if (_grid == null) return new Vector2Int(-1, -1);
        var candidates = new List<Vector2Int>();
        for (int x = 0; x < _grid.WorldSize; x++)
        {
            for (int y = 0; y < _grid.WorldSize; y++)
            {
                Vector2Int position = new Vector2Int(x, y);
                if (position != excludedPosition && IsAppleHost(position)) candidates.Add(position);
            }
        }
        return candidates.Count == 0 ? new Vector2Int(-1, -1) :
            candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }

    private bool IsFreeAppleTile(Vector2Int position, Vector2Int excludedPosition)
    {
        return position != excludedPosition && IsAppleHost(position);
    }

    private bool IsAppleHost(Vector2Int position)
    {
        if (_grid == null || !_grid.IsInBounds(position.x, position.y) ||
            _tail.Contains(position) || (_hasApple && position == _apple)) return false;
        GridTile tile = _grid.GetTile(position);
        return tile != null && !tile.HasPlant;
    }

    private void ClearRuntimeState()
    {
        if (_visualRoot != null) Destroy(_visualRoot);
        if (_hatVisual != null) Destroy(_hatVisual);
        _visualRoot = null;
        _hatVisual = null;
        _equipped = false;
        _owner = null;
        _tail.Clear();
        _hasApple = false;
        _apple = Vector2Int.zero;
        _nextApple = new Vector2Int(-1, -1);
    }

    private void RebuildVisuals()
    {
        if (_visualRoot != null) Destroy(_visualRoot);
        _visualRoot = null;
        if (_hatVisual != null) Destroy(_hatVisual);
        _hatVisual = null;
        if (!_equipped) return;

        _visualRoot = new GameObject("DinosaurTailVisuals");
        _visualRoot.transform.SetParent(transform, false);
        foreach (Vector2Int segment in _tail)
            CreateMarker("DinosaurTail", segment, new Color(0.15f, 0.48f, 0.16f), 0.72f, 0.18f);
        if (_hasApple)
            CreateMarker("DinosaurApple", _apple, new Color(0.9f, 0.10f, 0.08f), 0.38f, 0.34f);

        if (_owner != null)
        {
            _hatVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _hatVisual.name = "DinosaurHat";
            _hatVisual.transform.SetParent(_owner.transform, false);
            _hatVisual.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            _hatVisual.transform.localScale = new Vector3(0.28f, 0.16f, 0.28f);
            SetColor(_hatVisual, new Color(0.11f, 0.42f, 0.15f));
            RemoveCollider(_hatVisual);
        }
    }

    private void CreateMarker(string name, Vector2Int position, Color color, float width, float height)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = name;
        marker.transform.SetParent(_visualRoot.transform, false);
        marker.transform.position = new Vector3(position.x, height * 0.5f, position.y);
        marker.transform.localScale = new Vector3(width, height, width);
        SetColor(marker, color);
        RemoveCollider(marker);
    }

    private static void SetColor(GameObject target, Color color)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null) return;
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = color;
        renderer.material = material;
    }

    private static void RemoveCollider(GameObject target)
    {
        Collider collider = target.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
    }
}

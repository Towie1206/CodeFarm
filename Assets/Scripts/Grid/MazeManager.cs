// MazeManager.cs
// Persistent perfect-maze challenge for the post-curriculum Sandbox. Maze
// walls are an overlay rather than PlantBase instances: a wall belongs between
// tiles, while a treasure is a virtual entity on exactly one tile.
using System;
using System.Collections.Generic;
using UnityEngine;

public class MazeManager : MonoBehaviour
{
    private const int NorthWall = 1;
    private const int EastWall = 2;
    private const int SouthWall = 4;
    private const int WestWall = 8;
    private const int MaxTreasureRelocations = 299;

    private GridManager _grid;
    private int _size;
    private int[] _walls;
    private Vector2Int _origin;
    private Vector2Int _entry;
    private Vector2Int _treasure;
    private Vector2Int _nextTreasure;
    private int _treasureGold;
    private int _treasureRelocations;
    private GameObject _visualRoot;

    public bool IsActive => _walls != null && _walls.Length == _size * _size;
    public int Size => _size;
    public Vector2Int Origin => _origin;
    public Vector2Int Entry => _entry;
    public Vector2Int Treasure => _treasure;
    public int TreasureGold => _treasureGold;
    public int TreasureRelocations => _treasureRelocations;

    public event Action OnMazeChanged;

    public void Initialize(GridManager grid)
    {
        _grid = grid;
    }

    /// <summary>Only a harvest-ready Bush can be transformed into a maze entrance.</summary>
    public bool CanCreateAt(Vector2Int position)
    {
        if (IsActive || _grid == null || _grid.WorldSize < 2 ||
            !_grid.IsInBounds(position.x, position.y)) return false;
        if (GameManager.Instance != null && GameManager.Instance.dinosaurManager != null &&
            GameManager.Instance.dinosaurManager.IsEquipped) return false;
        if (GameManager.Instance == null || GameManager.Instance.unlocks == null ||
            !GameManager.Instance.unlocks.IsUnlocked(UnlockType.Mazes))
            return false;

        GridTile tile = _grid.GetTile(position);
        return tile != null && tile.EntityType == EntityType.Bush && tile.Plant.CanHarvest;
    }

    /// <summary>
    /// Each Maze Research tier doubles both the WeirdSubstance required for
    /// one side-length and the Gold stored in one maze area.
    /// </summary>
    public int SubstancePerMazeSide
    {
        get
        {
            int level = GameManager.Instance != null && GameManager.Instance.unlocks != null
                ? GameManager.Instance.unlocks.NumUnlocked(UnlockType.Mazes)
                : 0;
            return level <= 0 ? 0 : 1 << Mathf.Min(level - 1, 30);
        }
    }

    public bool TryGetMazeSize(int substanceAmount, out int mazeSize)
    {
        mazeSize = 0;
        int perSide = SubstancePerMazeSide;
        if (_grid == null || perSide <= 0 || substanceAmount < perSide ||
            substanceAmount % perSide != 0)
            return false;

        mazeSize = substanceAmount / perSide;
        return mazeSize >= 1 && mazeSize <= _grid.WorldSize;
    }

    public int SubstanceNeededForCurrentMaze => IsActive ? _size * SubstancePerMazeSide : 0;

    /// <summary>
    /// Clears the current farm and carves a deterministic perfect maze. The
    /// farthest tile from the Bush entrance becomes the treasure destination.
    /// </summary>
    public bool TryCreateMaze(Vector2Int entrance)
    {
        return TryCreateMaze(entrance, _grid != null ? _grid.WorldSize * SubstancePerMazeSide : 0);
    }

    /// <summary>
    /// Creates an n x n maze when n * SubstancePerMazeSide WeirdSubstance
    /// was used. A small maze remains a bounded square within the farm, with
    /// its source Bush kept as its entrance.
    /// </summary>
    public bool TryCreateMaze(Vector2Int entrance, int substanceAmount)
    {
        if (!CanCreateAt(entrance) || !TryGetMazeSize(substanceAmount, out int mazeSize)) return false;

        _grid.Clear();
        _size = mazeSize;
        _origin = GetMazeOrigin(entrance, _size);
        _entry = entrance;
        _walls = new int[_size * _size];
        for (int i = 0; i < _walls.Length; i++) _walls[i] = NorthWall | EastWall | SouthWall | WestWall;

        CarvePerfectMaze(entrance);
        _treasure = FindFarthestFrom(entrance);
        _treasureGold = BaseTreasureGold;
        _treasureRelocations = 0;
        _nextTreasure = FindNextTreasurePosition();
        GameManager.Instance?.droneManager?.MoveAllTo(entrance);
        RebuildVisuals();
        OnMazeChanged?.Invoke();
        return true;
    }

    public bool CanMove(Vector2Int from, Direction direction)
    {
        if (!IsActive) return true;
        if (!IsInMaze(from)) return false;

        Vector2Int offset = DirectionOffset(direction);
        Vector2Int target = from + offset;
        if (!IsInMaze(target)) return false;
        return (_walls[Index(from)] & DirectionWall(direction)) == 0;
    }

    public bool IsInMaze(Vector2Int position) => IsActive &&
        position.x >= _origin.x && position.x < _origin.x + _size &&
        position.y >= _origin.y && position.y < _origin.y + _size;

    public EntityType GetEntityAt(Vector2Int position)
    {
        if (!IsInMaze(position)) return EntityType.None;
        return position == _treasure ? EntityType.Treasure : EntityType.Hedge;
    }

    public bool TryGetNextTreasurePosition(out Vector2Int destination)
    {
        destination = _nextTreasure;
        return IsInMaze(_nextTreasure) && _nextTreasure != _treasure &&
            _treasureRelocations < MaxTreasureRelocations;
    }

    public bool CanReuseMazeAt(Vector2Int position, int substanceAmount)
    {
        return IsActive && position == _treasure &&
            substanceAmount == SubstanceNeededForCurrentMaze &&
            TryGetNextTreasurePosition(out _);
    }

    /// <summary>
    /// The optional repeated-maze challenge moves the chest, adds another
    /// full maze reward, and may open one wall so later solves can contain
    /// loops. It never changes the maze's size or entrance.
    /// </summary>
    public bool TryReuseMaze(Vector2Int position, int substanceAmount)
    {
        if (!CanReuseMazeAt(position, substanceAmount)) return false;

        _treasure = _nextTreasure;
        _treasureRelocations++;
        _treasureGold += BaseTreasureGold;
        RemoveRandomInternalWall();
        _nextTreasure = _treasureRelocations < MaxTreasureRelocations
            ? FindNextTreasurePosition()
            : new Vector2Int(-1, -1);
        RebuildVisuals();
        OnMazeChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Harvest ends the active maze. Only the treasure tile awards gold;
    /// harvesting elsewhere is an intentional failed maze attempt.
    /// </summary>
    public bool TryHarvest(Vector2Int position, out List<ItemStack> drops)
    {
        drops = null;
        if (!IsActive) return false;

        bool foundTreasure = position == _treasure;
        int reward = _treasureGold;
        ClearMaze();

        if (foundTreasure)
            drops = new List<ItemStack> { new ItemStack(ItemType.Gold, reward) };
        return true;
    }

    public MazeSave CaptureSave()
    {
        if (!IsActive) return null;
        return new MazeSave
        {
            active = true,
            size = _size,
            originX = _origin.x,
            originY = _origin.y,
            entryX = _entry.x,
            entryY = _entry.y,
            treasureX = _treasure.x,
            treasureY = _treasure.y,
            nextTreasureX = _nextTreasure.x,
            nextTreasureY = _nextTreasure.y,
            treasureGold = _treasureGold,
            treasureRelocations = _treasureRelocations,
            walls = new List<int>(_walls),
        };
    }

    /// <summary>Restores a validated overlay after GridManager has restored its size.</summary>
    public void RestoreMaze(MazeSave save)
    {
        ClearMaze(notify: false);
        if (save == null || !save.active || _grid == null) return;
        if (save.size < 1 || save.size > _grid.WorldSize || save.walls == null ||
            save.walls.Count != save.size * save.size)
        {
            Debug.LogWarning("[Maze] Ignored invalid saved maze state.");
            return;
        }

        _grid.Clear();
        _size = save.size;
        _origin = new Vector2Int(save.originX, save.originY);
        if (_origin.x < 0 || _origin.y < 0 ||
            _origin.x + _size > _grid.WorldSize || _origin.y + _size > _grid.WorldSize)
        {
            Debug.LogWarning("[Maze] Ignored saved maze with invalid origin.");
            _walls = null;
            _size = 0;
            return;
        }
        _entry = ClampToMaze(save.entryX, save.entryY);
        _treasure = ClampToMaze(save.treasureX, save.treasureY);
        _walls = save.walls.ToArray();
        _treasureGold = save.treasureGold > 0 ? save.treasureGold : BaseTreasureGold;
        _treasureRelocations = Mathf.Clamp(save.treasureRelocations, 0, MaxTreasureRelocations);
        _nextTreasure = new Vector2Int(save.nextTreasureX, save.nextTreasureY);
        if (!IsInMaze(_nextTreasure) || _nextTreasure == _treasure ||
            _treasureRelocations >= MaxTreasureRelocations)
            _nextTreasure = _treasureRelocations < MaxTreasureRelocations
                ? FindNextTreasurePosition()
                : new Vector2Int(-1, -1);
        RebuildVisuals();
        OnMazeChanged?.Invoke();
    }

    public void ClearMaze() => ClearMaze(notify: true);

    private void ClearMaze(bool notify)
    {
        if (_visualRoot != null) Destroy(_visualRoot);
        _visualRoot = null;
        _walls = null;
        _size = 0;
        _origin = Vector2Int.zero;
        _nextTreasure = new Vector2Int(-1, -1);
        _treasureGold = 0;
        _treasureRelocations = 0;
        if (notify) OnMazeChanged?.Invoke();
    }

    private void CarvePerfectMaze(Vector2Int start)
    {
        var visited = new bool[_size * _size];
        var stack = new Stack<Vector2Int>();
        // Wall layout varies per use; the finished wall mask is saved, so a
        // reload resumes the same challenge rather than rerolling it.
        var random = new System.Random(unchecked(
            Environment.TickCount ^ (int)DateTime.UtcNow.Ticks ^
            _size * 7919 ^ start.x * 397 ^ start.y * 101));

        stack.Push(start);
        visited[Index(start)] = true;
        Direction[] directions = { Direction.North, Direction.East, Direction.South, Direction.West };

        while (stack.Count > 0)
        {
            Vector2Int current = stack.Peek();
            var candidates = new List<Direction>();
            foreach (Direction direction in directions)
            {
                Vector2Int next = current + DirectionOffset(direction);
                if (IsInMaze(next) && !visited[Index(next)])
                    candidates.Add(direction);
            }

            if (candidates.Count == 0)
            {
                stack.Pop();
                continue;
            }

            Direction chosen = candidates[random.Next(candidates.Count)];
            Vector2Int target = current + DirectionOffset(chosen);
            RemoveWall(current, chosen);
            RemoveWall(target, Opposite(chosen));
            visited[Index(target)] = true;
            stack.Push(target);
        }
    }

    private Vector2Int FindFarthestFrom(Vector2Int start)
    {
        var distance = new int[_size * _size];
        for (int i = 0; i < distance.Length; i++) distance[i] = -1;

        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        distance[Index(start)] = 0;
        Vector2Int farthest = start;
        Direction[] directions = { Direction.North, Direction.East, Direction.South, Direction.West };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (distance[Index(current)] > distance[Index(farthest)]) farthest = current;

            foreach (Direction direction in directions)
            {
                if (!CanMove(current, direction)) continue;
                Vector2Int next = current + DirectionOffset(direction);
                if (distance[Index(next)] >= 0) continue;
                distance[Index(next)] = distance[Index(current)] + 1;
                queue.Enqueue(next);
            }
        }
        return farthest;
    }

    private void RemoveWall(Vector2Int tile, Direction direction)
    {
        int index = Index(tile);
        _walls[index] &= ~DirectionWall(direction);
    }

    private void RebuildVisuals()
    {
        if (!IsActive) return;
        if (_visualRoot != null) Destroy(_visualRoot);

        _visualRoot = new GameObject("MazeVisuals");
        _visualRoot.transform.SetParent(transform, false);

        for (int x = _origin.x; x < _origin.x + _size; x++)
        {
            for (int y = _origin.y; y < _origin.y + _size; y++)
            {
                Vector2Int tile = new Vector2Int(x, y);
                int walls = _walls[Index(tile)];
                if ((walls & NorthWall) != 0) CreateWall(new Vector3(x, 0.34f, y + 0.5f), new Vector3(1.04f, 0.68f, 0.09f));
                if ((walls & WestWall) != 0) CreateWall(new Vector3(x - 0.5f, 0.34f, y), new Vector3(0.09f, 0.68f, 1.04f));
                if (y == _origin.y && (walls & SouthWall) != 0) CreateWall(new Vector3(x, 0.34f, y - 0.5f), new Vector3(1.04f, 0.68f, 0.09f));
                if (x == _origin.x + _size - 1 && (walls & EastWall) != 0) CreateWall(new Vector3(x + 0.5f, 0.34f, y), new Vector3(0.09f, 0.68f, 1.04f));
            }
        }

        GameObject chest = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chest.name = "MazeTreasure";
        chest.transform.SetParent(_visualRoot.transform, false);
        chest.transform.position = new Vector3(_treasure.x, 0.30f, _treasure.y);
        chest.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
        SetColor(chest, new Color(1f, 0.72f, 0.08f));
        RemoveCollider(chest);
    }

    private void CreateWall(Vector3 position, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "MazeHedge";
        wall.transform.SetParent(_visualRoot.transform, false);
        wall.transform.position = position;
        wall.transform.localScale = scale;
        SetColor(wall, new Color(0.10f, 0.40f, 0.12f));
        RemoveCollider(wall);
    }

    private static void SetColor(GameObject target, Color color)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null)
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            renderer.material = material;
        }
    }

    private static void RemoveCollider(GameObject target)
    {
        Collider collider = target.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
    }

    private int Index(Vector2Int position)
    {
        Vector2Int local = position - _origin;
        return local.y * _size + local.x;
    }

    private int BaseTreasureGold => _size * _size * SubstancePerMazeSide;

    private Vector2Int GetMazeOrigin(Vector2Int entrance, int mazeSize)
    {
        int maxOrigin = _grid.WorldSize - mazeSize;
        return new Vector2Int(
            Mathf.Clamp(entrance.x - mazeSize / 2, 0, maxOrigin),
            Mathf.Clamp(entrance.y - mazeSize / 2, 0, maxOrigin));
    }

    private Vector2Int ClampToMaze(int x, int y) => new Vector2Int(
        Mathf.Clamp(x, _origin.x, _origin.x + _size - 1),
        Mathf.Clamp(y, _origin.y, _origin.y + _size - 1));

    private Vector2Int FindNextTreasurePosition()
    {
        if (_size <= 1) return new Vector2Int(-1, -1);

        int currentIndex = Index(_treasure);
        int pick = CreateRandom().Next(_size * _size - 1);
        if (pick >= currentIndex) pick++;
        return new Vector2Int(_origin.x + pick % _size, _origin.y + pick / _size);
    }

    private void RemoveRandomInternalWall()
    {
        var candidates = new List<KeyValuePair<Vector2Int, Direction>>();
        Direction[] directions = { Direction.North, Direction.East };
        for (int x = _origin.x; x < _origin.x + _size; x++)
        {
            for (int y = _origin.y; y < _origin.y + _size; y++)
            {
                Vector2Int tile = new Vector2Int(x, y);
                foreach (Direction direction in directions)
                {
                    Vector2Int next = tile + DirectionOffset(direction);
                    if (IsInMaze(next) && (_walls[Index(tile)] & DirectionWall(direction)) != 0)
                        candidates.Add(new KeyValuePair<Vector2Int, Direction>(tile, direction));
                }
            }
        }

        if (candidates.Count == 0 || CreateRandom().Next(2) == 0) return;
        KeyValuePair<Vector2Int, Direction> selected = candidates[CreateRandom().Next(candidates.Count)];
        RemoveWall(selected.Key, selected.Value);
        RemoveWall(selected.Key + DirectionOffset(selected.Value), Opposite(selected.Value));
    }

    private System.Random CreateRandom() => new System.Random(unchecked(
        Environment.TickCount ^ (int)DateTime.UtcNow.Ticks ^ _size * 7919 ^
        _treasureRelocations * 397 ^ _treasure.x * 101 ^ _treasure.y * 53));

    private static Direction Opposite(Direction direction)
    {
        switch (direction)
        {
            case Direction.North: return Direction.South;
            case Direction.East: return Direction.West;
            case Direction.South: return Direction.North;
            default: return Direction.East;
        }
    }

    private static int DirectionWall(Direction direction)
    {
        switch (direction)
        {
            case Direction.North: return NorthWall;
            case Direction.East: return EastWall;
            case Direction.South: return SouthWall;
            default: return WestWall;
        }
    }

    private static Vector2Int DirectionOffset(Direction direction)
    {
        switch (direction)
        {
            case Direction.North: return Vector2Int.up;
            case Direction.East: return Vector2Int.right;
            case Direction.South: return Vector2Int.down;
            default: return Vector2Int.left;
        }
    }
}

[Serializable]
public class MazeSave
{
    public bool active;
    public int size;
    public int originX, originY;
    public int entryX;
    public int entryY;
    public int treasureX;
    public int treasureY;
    public int nextTreasureX, nextTreasureY;
    public int treasureGold;
    public int treasureRelocations;
    public List<int> walls;
}

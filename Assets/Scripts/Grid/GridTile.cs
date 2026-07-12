// ═══════════════════════════════════════════════════════════════
// GridTile.cs  –  Dữ liệu của một ô trong farm
// ═══════════════════════════════════════════════════════════════
using UnityEngine;

public class GridTile
{
    // ── Position ─────────────────────────────────────────────────
    public Vector2Int Position { get; }
    public int X => Position.x;
    public int Y => Position.y;

    // ── State ────────────────────────────────────────────────────
    public GroundType GroundType { get; set; } = GroundType.Grassland;
    public PlantBase  Plant      { get; set; } = null;
    public float      WaterLevel { get; private set; } = 0f;

    // ── Derived ──────────────────────────────────────────────────
    public bool       HasPlant   => Plant != null;
    public bool       IsEmpty    => Plant == null;
    public EntityType EntityType => HasPlant ? Plant.EntityType : EntityType.None;

    // ── Constructor ──────────────────────────────────────────────
    public GridTile(int x, int y) => Position = new Vector2Int(x, y);

    // ── Water ────────────────────────────────────────────────────
    public void AddWater(float amount)
        => WaterLevel = Mathf.Clamp01(WaterLevel + amount);

    public void TickWater(float dt)
    {
        if (WaterLevel > 0f)
            WaterLevel = Mathf.Clamp01(WaterLevel - 0.02f * dt);
    }
}

using UnityEngine;

public sealed class FieldDungeonMap : MonoBehaviour
{
    private const float WallThickness = 1f;
    private const float GateInset = FieldStageGate.ActivationRadius + .25f;

    public SpriteRenderer Surface { get; private set; }
    public Vector2 GatePosition { get; private set; }

    public static FieldDungeonMap Create(Transform parent, string name, Sprite art)
    {
        var room = new GameObject(name);
        room.SetActive(false);
        room.transform.SetParent(parent, false);
        room.transform.position = Vector3.zero;

        var map = room.AddComponent<FieldDungeonMap>();
        map.Surface = room.AddComponent<SpriteRenderer>();
        map.Surface.sprite = art;
        map.Surface.sortingOrder = -100;

        Vector2 size = art.bounds.size;
        Vector2 floorHalfSize = size * .5f - Vector2.one * WallThickness;
        Vector2 wallCenter = floorHalfSize + Vector2.one * (WallThickness * .5f);
        map.AddWall("North Wall", new Vector2(0f, wallCenter.y), new Vector2(size.x, WallThickness));
        map.AddWall("South Wall", new Vector2(0f, -wallCenter.y), new Vector2(size.x, WallThickness));
        map.AddWall("West Wall", new Vector2(-wallCenter.x, 0f), new Vector2(WallThickness, floorHalfSize.y * 2f));
        map.AddWall("East Wall", new Vector2(wallCenter.x, 0f), new Vector2(WallThickness, floorHalfSize.y * 2f));
        map.GatePosition = room.transform.TransformPoint(floorHalfSize - Vector2.one * GateInset);
        return map;
    }

    internal Vector2 KeepProjectileInside(Vector2 position, Vector2 padding)
    {
        Vector2 center = Surface.bounds.center;
        Vector2 limit = (Vector2)Surface.bounds.extents - Vector2.one * (WallThickness + .02f) - padding;
        limit = Vector2.Max(Vector2.zero, limit);
        Vector2 offset = position - center;
        return center + new Vector2(Mathf.Clamp(offset.x, -limit.x, limit.x),
            Mathf.Clamp(offset.y, -limit.y, limit.y));
    }

    private void AddWall(string name, Vector2 center, Vector2 size)
    {
        var wall = new GameObject(name);
        wall.transform.SetParent(transform, false);
        wall.transform.localPosition = center;
        wall.AddComponent<BoxCollider2D>().size = size;
    }
}

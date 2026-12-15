using System;
using UnityEngine;

public sealed class FieldEnemyAnimation
{
    private const int FramesPerCycle = 4;
    public const float FollowThroughDuration = 0.22f;

    // Existing facing order: South, SouthWest, West, NorthWest, North, NorthEast, East, SouthEast.
    private static readonly int[] RowByFacing = { 0, 1, 1, 2, 2, 2, 1, 1 };
    private static readonly int[] SkeletonRowByFacing = { 0, 1, 2, 3, 4, 3, 2, 1 };
    private static readonly string[] DragonRowNames = { "South", "East", "North" };
    private static readonly string[] SkeletonRowNames =
        { "South", "SouthEast", "East", "NorthEast", "North" };

    private readonly Sprite[,] walk;
    private readonly Sprite[,] attack;
    private readonly bool dragon;
    private readonly bool restingFlip;
    private readonly float strideLift;
    private float phase;

    public SpriteRenderer Renderer { get; }

    private FieldEnemyAnimation(SpriteRenderer source, Sprite[] sprites, bool dragon)
    {
        this.dragon = dragon;
        string[] rowNames = dragon ? DragonRowNames : SkeletonRowNames;
        walk = new Sprite[rowNames.Length, FramesPerCycle];
        attack = new Sprite[rowNames.Length, FramesPerCycle];

        var visual = new GameObject("AnimatedMonsterVisual");
        visual.transform.SetParent(source.transform, false);

        Renderer = visual.AddComponent<SpriteRenderer>();
        Renderer.sprite = source.sprite;
        Renderer.sharedMaterial = source.sharedMaterial;
        Renderer.sortingLayerID = source.sortingLayerID;
        Renderer.sortingOrder = source.sortingOrder;
        Renderer.color = source.color;
        Renderer.maskInteraction = source.maskInteraction;
        Renderer.flipY = source.flipY;
        restingFlip = source.flipX;
        strideLift = dragon ? 0.035f : 0.025f;
        source.enabled = false;

        foreach (var sprite in sprites)
        {
            string[] parts = sprite.name.Split('_');
            if (parts.Length != 3 || !int.TryParse(parts[2], out int frame) ||
                frame < 0 || frame >= FramesPerCycle)
                continue;

            int row = Array.IndexOf(rowNames, parts[1]);
            if (row >= 0)
            {
                var cycle = parts[0] == "Walk" ? walk : attack;
                cycle[row, frame] = sprite;
            }
        }
    }

    public static FieldEnemyAnimation Create(string objectName, SpriteRenderer source)
    {
        if (source == null) return null;

        string set = objectName switch
        {
            "Monster_01" => "SkeletonSwordsman",
            "Monster_02" => "SkeletonArcher",
            "Boss_01" => "DragonBoss",
            _ => null
        };
        if (set == null) return null;

        var sprites = Resources.LoadAll<Sprite>($"FieldEnemySprites/{set}/Animation");
        return sprites.Length == 0 ? null : new FieldEnemyAnimation(source, sprites, set == "DragonBoss");
    }

    public void UpdatePose(int facing, Sprite idle, bool walking, float speed, int attackFrame)
    {
        Sprite pose = null;
        float lift = 0f;
        float tilt = 0f;
        int row = (dragon ? RowByFacing : SkeletonRowByFacing)[facing];
        bool mirrored = facing is 1 or 2 or 3;

        if (attackFrame >= 0)
        {
            phase = 0f;
            pose = attack[row, attackFrame];
        }
        else if (walking)
        {
            phase = Mathf.Repeat(phase + Time.deltaTime * speed * 0.65f, 1f);
            pose = walk[row, (int)(phase * FramesPerCycle)];

            float stride = phase * 2f * Mathf.PI;
            lift = strideLift * (1f - Mathf.Cos(2f * stride));
            tilt = (mirrored ? -1f : 1f) * 1.8f * Mathf.Sin(stride);
        }
        else
        {
            phase = 0f;
        }

        Renderer.sprite = pose != null ? pose : idle;
        Renderer.flipX = pose != null ? mirrored && (!dragon || row == 1) : restingFlip;
        Renderer.transform.localPosition = new Vector3(0f, lift, 0f);
        Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
    }
}

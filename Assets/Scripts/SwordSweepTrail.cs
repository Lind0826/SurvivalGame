using UnityEngine;

public sealed class SwordSweepTrail : MonoBehaviour
{
    private const float Duration = 0.28f;
    private const float Radius = 1.48f;
    private const float ArcAngle = 67f;
    private const int TextureSize = 144;

    private static Sprite sweepSprite;
    private SpriteRenderer visual;
    private Color tint;
    private float elapsed;

    public static void Show(Vector2 origin, Vector2 facing, ElementType element, SpriteRenderer reference)
    {
        if (sweepSprite == null)
            sweepSprite = CreateSweepSprite();

        GameObject streak = new GameObject("SwordSweepTrail");
        streak.transform.position = origin;
        float angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        streak.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        var trail = streak.AddComponent<SwordSweepTrail>();
        trail.visual = streak.AddComponent<SpriteRenderer>();
        trail.visual.sprite = sweepSprite;
        trail.visual.sortingLayerID = reference != null ? reference.sortingLayerID : 0;
        trail.visual.sortingOrder = reference != null ? reference.sortingOrder + 2 : 12;

        trail.tint = element switch
        {
            ElementType.Fire => new Color32(255, 98, 39, 255),
            ElementType.Water => new Color32(63, 173, 255, 255),
            ElementType.Wind => new Color32(112, 248, 145, 255),
            ElementType.Earth => new Color32(241, 192, 75, 255),
            _ => new Color32(242, 241, 225, 255)
        };
        trail.visual.color = Color.Lerp(trail.tint, Color.white, 0.22f);
        Destroy(streak, Duration);
    }

    private void Update()
    {
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
        {
            Destroy(gameObject);
            return;
        }

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / Duration);
        Color color = Color.Lerp(tint, Color.white, 0.22f * (1f - progress));
        color.a = (1f - progress) * (1f - progress);
        visual.color = color;
        transform.localScale = Vector3.one * (1f + 0.12f * progress);
    }

    private static Sprite CreateSweepSprite()
    {
        const float extent = Radius + 0.22f;
        var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[TextureSize * TextureSize];

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                Vector2 point = (new Vector2(x + 0.5f, y + 0.5f) / TextureSize * 2f - Vector2.one) * extent;
                float degrees = Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg;
                float sweep = (ArcAngle - degrees) / (2f * ArcAngle);
                if (sweep <= 0f || sweep >= 1f) continue;

                float taper = Mathf.Clamp01(sweep * 5f) * Mathf.Clamp01((1f - sweep) * 11f);
                float thickness = Mathf.Lerp(0.055f, 0.29f, sweep) * taper;
                float radius = point.magnitude;
                float outside = Mathf.Abs(radius - (Radius - thickness * 0.32f));
                float edge = Mathf.Max(0.001f, thickness * 0.65f);
                float band = 1f - Mathf.SmoothStep(0f, 1f, outside / edge);
                float rim = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(radius - Radius) / Mathf.Max(0.001f, thickness * 0.23f));
                float alpha = Mathf.Max(band * 0.93f, rim * 0.85f) * taper;
                pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)(255f * alpha));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f), TextureSize / (extent * 2f));
    }
}

using UnityEngine;

public sealed class SwordSweepTrail : MonoBehaviour
{
    private const float Duration = 0.24f;
    private const float Radius = 1.48f;
    private const float ArcAngle = 81f;
    private const float StartAngle = 55f;
    private const float EndAngle = -65f;
    private const float EchoLag = 0.12f;
    private const int TextureSize = 144;

    private const int WidthSteps = 10;
    private static readonly Sprite[] widths = new Sprite[WidthSteps];
    private static Sprite impactSprite;
    private bool impact;
    private static Sprite SweepWidth(int step)
    {
        if (widths[step] == null)
            widths[step] = CreateSweepSprite(Mathf.Lerp(1f, .055f, step / (float)(WidthSteps - 1)));
        return widths[step];
    }
    private SpriteRenderer visual;
    private SpriteRenderer echo;
    private float facingAngle;
    private Color tint;
    private float elapsed;

    public static void Show(Transform wielder, Vector2 origin, Vector2 facing, ElementType element, SpriteRenderer reference)
    {
        GameObject streak = new GameObject("SwordSweepTrail");
        streak.transform.position = origin;
        streak.transform.SetParent(wielder, true);
        var trail = streak.AddComponent<SwordSweepTrail>();
        trail.facingAngle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;

        int sortingLayer = reference != null ? reference.sortingLayerID : 0;
        int sortingOrder = reference != null ? reference.sortingOrder : 10;
        trail.visual = trail.CreateArc("Blade", sortingLayer, sortingOrder + 2);
        trail.echo = trail.CreateArc("Afterimage", sortingLayer, sortingOrder + 1);

        trail.tint = element switch
        {
            ElementType.Fire => new Color32(255, 98, 39, 255),
            ElementType.Water => new Color32(63, 173, 255, 255),
            ElementType.Wind => new Color32(112, 248, 145, 255),
            ElementType.Earth => new Color32(241, 192, 75, 255),
            _ => new Color32(255, 166, 55, 255)
        };
        trail.Animate(0f);
        Destroy(streak, Duration);
    }

    public static void ShowImpact(Vector2 point, SpriteRenderer reference)
    {
        if (impactSprite == null)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float radius = (new Vector2(x + .5f, y + .5f) / size - Vector2.one * .5f).magnitude * 2f;
                    Color color = Color.Lerp(Color.white, new Color(1f, .63f, .10f), Mathf.SmoothStep(0f, 1f, (radius - .43f) / .32f));
                    color.a = 1f - Mathf.SmoothStep(0f, 1f, (radius - .60f) / .38f);
                    pixels[y * size + x] = color;
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            impactSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * .5f, size);
        }
        var obj = new GameObject("SwordImpact");
        obj.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, -11f));
        var flash = obj.AddComponent<SwordSweepTrail>();
        flash.impact = true;
        flash.visual = obj.AddComponent<SpriteRenderer>();
        flash.visual.sprite = impactSprite;
        flash.visual.sortingLayerID = reference != null ? reference.sortingLayerID : 0;
        flash.visual.sortingOrder = reference != null ? reference.sortingOrder + 12 : 22;
        flash.AnimateImpact(0f);
        Destroy(obj, Duration);
    }

    private void AnimateImpact(float progress)
    {
        float pinch = Mathf.SmoothStep(0f, 1f, (progress - .18f) / .56f);
        transform.localScale = new Vector3(Mathf.Lerp(.45f, .032f, pinch), Mathf.Lerp(.45f, 1.24f, pinch), 1f);
        visual.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, (progress - .65f) / .35f));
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
        if (impact) AnimateImpact(progress);
        else Animate(progress);
    }

    private SpriteRenderer CreateArc(string arcName, int sortingLayer, int sortingOrder)
    {
        var arc = new GameObject(arcName);
        arc.transform.SetParent(transform, false);
        var renderer = arc.AddComponent<SpriteRenderer>();
        renderer.sprite = SweepWidth(0);
        renderer.sortingLayerID = sortingLayer;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private void Animate(float progress)
    {
        int step = Mathf.RoundToInt(Mathf.SmoothStep(0f, 1f, (progress - .16f) / .64f) * (WidthSteps - 1));
        visual.sprite = SweepWidth(step);
        echo.sprite = SweepWidth(WidthSteps - 1);
        float fade = 1f - Mathf.SmoothStep(0f, 1f, (progress - 0.38f) / 0.62f);
        float buildup = Mathf.Lerp(.95f, 1f, progress / .10f);
        SetArc(visual, progress, Mathf.Lerp(0.83f, 1.04f, progress), buildup * fade, Mathf.Lerp(.96f, .15f, progress));

        float echoProgress = Mathf.Max(0f, progress - EchoLag);
        float echoBuildup = Mathf.SmoothStep(0f, 1f, (progress - EchoLag) / 0.24f);
        SetArc(echo, echoProgress, Mathf.Lerp(0.77f, 0.98f, echoProgress), 0.52f * echoBuildup * fade, 0.12f);
    }

    private void SetArc(SpriteRenderer arc, float progress, float scale, float opacity, float whiteMix)
    {
        // The slash accelerates toward the front and eases out on the far side.
        float rotation = Mathf.SmoothStep(StartAngle, EndAngle, progress);
        arc.transform.localRotation = Quaternion.Euler(0f, 0f, facingAngle + rotation);
        arc.transform.localScale = Vector3.one * scale;

        Color color = Color.Lerp(tint, Color.white, whiteMix);
        color.a = opacity;
        arc.color = color;
    }

    private static Sprite CreateSweepSprite(float width)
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
                float thickness = Mathf.Lerp(.045f, .47f, sweep) * taper * width;
                float radius = point.magnitude;
                float outside = Mathf.Abs(radius - (Radius - thickness * 0.32f));
                float edge = Mathf.Max(0.001f, thickness * 0.65f);
                float band = 1f - Mathf.SmoothStep(0f, 1f, outside / edge);
                float rim = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(radius - Radius) / Mathf.Max(0.001f, thickness * 0.23f));
                float alpha = Mathf.Clamp01(Mathf.Max(band, rim) * 1.6f) * taper;
                pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)(255f * alpha));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f), TextureSize / (extent * 2f));
    }
}

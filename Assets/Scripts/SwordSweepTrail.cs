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

    private static GameObject sweepPrefab;
    private bool usingParticles;

    // Replace the FIRE prefab's baked orange gradients on this instance only.
    private static void TintSweep(ParticleSystem ps, Color color)
    {
        var main = ps.main;
        var start = main.startColor;
        Color initial = start.Evaluate(0f);
        main.startColor = new Color(1f, 1f, 1f, initial.a) * new Color(initial.maxColorComponent, initial.maxColorComponent, initial.maxColorComponent, 1f);
        var lifetime = ps.colorOverLifetime;
        if (!lifetime.enabled) return;
        var gradient = lifetime.color.gradient;
        var keys = gradient.colorKeys;
        for (int i = 0; i < keys.Length; i++)
        {
            Color original = keys[i].color;
            float brightness = original.maxColorComponent;
            float white = brightness > 0f ? Mathf.Min(original.r, original.g, original.b) / brightness : 0f;
            keys[i].color = Color.Lerp(color, Color.white, white * .65f) * brightness;
        }
        gradient.SetKeys(keys, gradient.alphaKeys);
        lifetime.color = gradient;
    }

    private bool PlaySweep(int layer, int order, ElementType element)
    {
        if (sweepPrefab == null) sweepPrefab = Resources.Load<GameObject>("SwordsmanFireSweep");
        if (sweepPrefab == null) return false;
        var fx = Instantiate(sweepPrefab, transform, false);
        fx.transform.localPosition = Vector3.zero;
        fx.transform.localRotation = Quaternion.identity;
        transform.rotation = Quaternion.Euler(0, 0, facingAngle + 12f);
        fx.transform.localScale = Vector3.one * (Radius * .94f);
        foreach (var light in fx.GetComponentsInChildren<Light>(true)) light.gameObject.SetActive(false);
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.simulationSpeed = 1.6f;
            if (element != ElementType.None) TintSweep(ps, CircleCastFx.WeaponColor(element));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sortingLayerID = layer;
            r.sortingOrder = order + (ps.gameObject == fx ? 3 : 2);
        }
        var system = fx.GetComponent<ParticleSystem>();
        system.Simulate(.075f, true, true, false);
        system.Play(true);
        usingParticles = true;
        return true;
    }

    public static void Show(Transform wielder, Vector2 origin, Vector2 facing, ElementType element, SpriteRenderer reference)
    {
        GameObject streak = new GameObject("SwordSweepTrail");
        streak.transform.position = origin;
        streak.transform.SetParent(wielder, true);
        var trail = streak.AddComponent<SwordSweepTrail>();
        trail.facingAngle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;

        int sortingLayer = reference != null ? reference.sortingLayerID : 0;
        int sortingOrder = reference != null ? reference.sortingOrder : 10;
        if (trail.PlaySweep(sortingLayer, sortingOrder, element))
        {
            Destroy(streak, .42f);
            return;
        }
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

    private void Update()
    {
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
        {
            Destroy(gameObject);
            return;
        }

        elapsed += Time.deltaTime;
        if (usingParticles)
        {
            // Counter the full spiral so its bright sweep tracks the forward strike.
            transform.rotation = Quaternion.Euler(0, 0, facingAngle + 12f + Mathf.Min(elapsed, .24f) * 820f);
            return;
        }
        float progress = Mathf.Clamp01(elapsed / Duration);
        Animate(progress);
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

using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerSprintDust : MonoBehaviour
{
    private const int TextureSize = 64;
    private const float DirectionMarkerDistance = 1.42f;
    private static readonly Color Soil = new Color32(174, 131, 81, 255);
    private static readonly Color LightSoil = new Color32(228, 187, 124, 255);

    private sealed class Puff
    {
        public SpriteRenderer Renderer;
        public Vector2 Position;
        public Vector2 Drift;
        public Vector2 Size;
        public Color Tint;
        public float Age;
        public float Lifetime;
        public float Expansion;
    }

    private readonly Puff[] puffs = new Puff[96];
    private CombatActor player;
    private Sprite dustSprite;
    private Sprite sparkSprite;
    private Sprite windSprite;
    private Sprite arrowSprite;
    private Sprite auraSprite;
    private SpriteRenderer aura;
    private readonly SpriteRenderer[] windMotes = new SpriteRenderer[8];
    private static readonly Color WindHighlight = new Color32(255, 248, 223, 255);
    private readonly SpriteRenderer[] wind = new SpriteRenderer[4];
    private SpriteRenderer arrow;
    private Vector2 previousPosition;
    private float remainingDistance;
    private int nextPuff;

    private void Awake()
    {
        player = GetComponent<CombatActor>();
        previousPosition = transform.position;
        var character = GetComponentInChildren<SpriteRenderer>();
        dustSprite = CreateSprite(DustDensity);
        sparkSprite = CreateSprite(SparkDensity);
        windSprite = CreateSprite(WindDensity);
        arrowSprite = CreateSprite(ArrowDensity);
        for (int i = 0; i < wind.Length; i++)
            wind[i] = CreateIndicator("SprintWind", windSprite, character, 2 + i);
        auraSprite = CreateSprite(WindAuraDensity);
        aura = CreateIndicator("SprintWindAura", auraSprite, character, 1);
        for (int i = 0; i < windMotes.Length; i++)
            windMotes[i] = CreateIndicator("SprintWindMote", sparkSprite, character, 6);
        arrow = CreateIndicator("SprintDirection", arrowSprite, character, 8);

        for (int i = 0; i < puffs.Length; i++)
        {
            var puffObject = new GameObject("SprintEffect");
            puffObject.transform.SetParent(transform, false);
            var renderer = puffObject.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            if (character != null)
            {
                renderer.sortingLayerID = character.sortingLayerID;
                renderer.sortingOrder = character.sortingOrder - 1;
            }

            puffs[i] = new Puff { Renderer = renderer };
        }
    }

    private void LateUpdate()
    {
        Vector2 position = transform.position;
        Vector2 movement = position - previousPosition;
        float distance = movement.magnitude;
        var flow = GameFlowManager.Instance;
        bool playing = flow == null || flow.currentState == GameFlowManager.FlowState.Playing;
        bool reset = !playing || distance >= 1f;

        bool sprinting = !reset && player.IsSprintingForEffects;
        var armor = player.Card(EquipmentSlotType.Armor);
        int level = armor?.equipmentType == EquipmentType.Boots
            ? Mathf.Clamp(armor.enhanceLevel, 0, EquipmentUpgradeManager.MaxEnhanceLevel)
            : 0;
        float strength = level / (float)EquipmentUpgradeManager.MaxEnhanceLevel;
        Color accent = GetBootColor(level > 0 ? armor.element : ElementType.None);
        UpdateIndicators(playing, sprinting, level, accent);

        if (!sprinting)
        {
            remainingDistance = 0f;
        }
        else if (distance > 0.001f)
        {
            Vector2 direction = movement / distance;
            float spacing = Mathf.Lerp(0.30f, 0.19f, strength);
            while (remainingDistance <= distance)
            {
                Vector2 foot = previousPosition + direction * remainingDistance + Vector2.down * 0.46f;
                EmitStep(foot, direction, strength, accent);
                remainingDistance += spacing;
            }
            remainingDistance -= distance;
        }

        previousPosition = position;
        foreach (Puff puff in puffs)
        {
            if (!puff.Renderer.enabled) continue;

            puff.Age += Time.deltaTime;
            if (reset || puff.Age >= puff.Lifetime)
            {
                puff.Renderer.enabled = false;
                continue;
            }

            float progress = puff.Age / puff.Lifetime;
            puff.Position += puff.Drift * Time.deltaTime;
            var visual = puff.Renderer.transform;
            visual.position = puff.Position;
            Vector2 size = puff.Size * Mathf.Lerp(1f, puff.Expansion, progress);
            visual.localScale = new Vector3(size.x, size.y, 1f);
            Color tint = puff.Tint;
            tint.a *= Mathf.SmoothStep(1f, 0f, progress);
            puff.Renderer.color = tint;
        }
    }

    private void EmitStep(Vector2 foot, Vector2 direction, float strength, Color accent)
    {
        Vector2 sideways = Vector2.Perpendicular(direction);
        float spread = Random.Range(-0.16f, 0.16f);
        float size = Random.Range(0.26f, 0.42f) * Mathf.Lerp(1f, 1.45f, strength);
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Vector2 position = foot - direction * 0.28f + sideways * spread;
        Vector2 drift = -direction * Random.Range(0.45f, 0.95f) + sideways * (spread * 2.5f);
        float lifetime = Mathf.Lerp(0.29f, 0.46f, strength);
        Color tint = Color.Lerp(Soil, LightSoil, Random.value);
        tint.a = Mathf.Lerp(0.66f, 0.89f, strength);
        Emit(dustSprite, position, drift, new Vector2(size * 1.55f, size), angle,
            tint, lifetime, 1.85f);

        if (strength >= 0.55f)
        {
            Color glint = Color.Lerp(LightSoil, accent, 0.46f);
            glint.a = strength * 0.62f;
            Emit(sparkSprite, position, drift * 1.6f, new Vector2(size * 0.76f, size * 0.24f), angle,
                glint, lifetime * 0.75f, 0.32f);
        }
    }

    private SpriteRenderer CreateIndicator(string indicatorName, Sprite sprite, SpriteRenderer character, int order)
    {
        var indicator = new GameObject(indicatorName);
        indicator.transform.SetParent(transform, false);
        var renderer = indicator.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = character != null ? character.sortingLayerID : 0;
        renderer.sortingOrder = (character != null ? character.sortingOrder : 0) + order;
        renderer.enabled = false;
        return renderer;
    }

    private void UpdateIndicators(bool playing, bool sprinting, int level, Color accent)
    {
        int tier = (level + 2) / 3;
        for (int i = 0; i < wind.Length; i++)
            wind[i].enabled = sprinting && tier > 0 && i < (tier == 3 ? 4 : tier);
        bool vivid = sprinting && tier == 3;
        aura.enabled = sprinting && tier > 0;
        int moteCount = sprinting ? (vivid ? windMotes.Length : tier == 2 ? 4 : 0) : 0;
        for (int i = 0; i < windMotes.Length; i++) windMotes[i].enabled = i < moteCount;
        arrow.enabled = playing;
        if (!playing) return;

        Vector2 direction = player.TravelDirection;
        Vector3 center = transform.position + Vector3.down * 0.10f;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
        float width = tier == 1 ? 0.39f : tier == 2 ? 0.67f : 1.19f;
        float height = tier == 1 ? 0.93f : tier == 2 ? 1.30f : 1.97f;
        float front = tier == 1 ? 0.50f : tier == 2 ? 0.54f : 0.67f;

        for (int i = 0; i < wind.Length && wind[i].enabled; i++)
        {
            float phase = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f - i * 1.3f);
            float spread = i < 2 ? 0f : (i == 2 ? -1f : 1f) * (0.23f + phase * 0.15f);
            float offset = front - i * (vivid ? 0.20f : 0.12f) - (i == 0 ? 0f : phase * 0.10f);
            float opacity = i == 0 ? 0.86f + pulse * 0.14f : (vivid ? 0.75f : 0.47f) - i * 0.06f + phase * 0.14f;
            float highlight = i == 0 ? (vivid ? 0.84f : 0.50f) : vivid ? 0.33f : 0.12f;
            Color tint = Color.Lerp(accent, WindHighlight, highlight);
            tint.a = opacity;
            wind[i].color = tint;
            Vector2 position = (Vector2)center + direction * offset + Vector2.Perpendicular(direction) * spread;
            var arc = wind[i].transform;
            arc.SetPositionAndRotation(new Vector3(position.x, position.y, center.z),
                Quaternion.Euler(0f, 0f, angle + (i >= 2 ? spread * 65f : 0f)));
            arc.localScale = new Vector3(width * (1f + i * 0.09f), height * (1f - i * 0.10f), 1f);
        }

        if (aura.enabled)
            AnimateWindAura(center, direction, angle, accent, pulse, level, tier, moteCount);

        var marker = arrow.transform;
        direction = player.SprintDirection;
        angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        marker.SetPositionAndRotation(center + (Vector3)direction * DirectionMarkerDistance,
            Quaternion.Euler(0f, 0f, angle));
        marker.localScale = new Vector3(0.39f, 0.32f, 1f);
        arrow.color = Color.Lerp(accent, WindHighlight, 0.62f);
    }

    private void AnimateWindAura(Vector3 center, Vector2 direction, float angle, Color accent,
        float pulse, int level, int tier, int moteCount)
    {
        float strength = Mathf.InverseLerp(1f, 9f, level);
        Vector3 forward = direction;
        Vector3 sideways = Vector2.Perpendicular(direction);

        float shellWidth = tier == 1 ? 0.64f : tier == 2 ? 0.93f : 1.38f;
        float shellHeight = tier == 1 ? 1.02f : tier == 2 ? 1.49f : 2.25f;
        float shellOffset = tier == 1 ? 0.40f : tier == 2 ? 0.46f : 0.60f;
        aura.transform.SetPositionAndRotation(center + forward * shellOffset, Quaternion.Euler(0f, 0f, angle));
        aura.transform.localScale = new Vector3(shellWidth + pulse * 0.05f, shellHeight, 1f);
        Color glow = Color.Lerp(accent, WindHighlight, 0.16f);
        glow.a = Mathf.Lerp(0.46f, 0.83f, strength) + pulse * 0.09f;
        aura.color = glow;

        for (int i = 0; i < moteCount; i++)
        {
            float phase = Mathf.Repeat(Time.time * (1.65f + strength * 0.55f) + i * 0.239f, 1f);
            float lane = (i % 2 == 0 ? 1f : -1f) * (0.23f + phase * (0.62f + (i % 3) * 0.09f));
            float drift = Mathf.Lerp(0.99f, -0.63f, phase);
            float spread = tier == 2 ? 0.72f : 1f;
            var mote = windMotes[i];
            mote.transform.SetPositionAndRotation(center + (forward * drift + sideways * lane) * spread,
                Quaternion.Euler(0f, 0f, angle - lane * 24f));

            float envelope = Mathf.Sin(phase * Mathf.PI);
            float length = Mathf.Lerp(0.13f, 0.43f + strength * 0.14f, phase);
            mote.transform.localScale = new Vector3(length * spread, (0.073f + envelope * 0.082f) * spread, 1f);
            Color spark = Color.Lerp(accent, WindHighlight, 0.64f);
            spark.a = envelope * (0.70f + strength * 0.27f);
            mote.color = spark;
        }
    }

    private void Emit(Sprite sprite, Vector2 position, Vector2 drift, Vector2 size, float angle,
        Color tint, float lifetime, float expansion)
    {
        Puff puff = puffs[nextPuff];
        nextPuff = (nextPuff + 1) % puffs.Length;
        puff.Position = position;
        puff.Drift = drift;
        puff.Size = size;
        puff.Tint = tint;
        puff.Age = 0f;
        puff.Lifetime = lifetime;
        puff.Expansion = expansion;

        var visual = puff.Renderer.transform;
        visual.position = position;
        visual.localScale = new Vector3(size.x, size.y, 1f);
        visual.localRotation = Quaternion.Euler(0f, 0f, angle);
        puff.Renderer.sprite = sprite;
        puff.Renderer.color = tint;
        puff.Renderer.enabled = true;
    }

    private static Color GetBootColor(ElementType element) => element switch
    {
        ElementType.Fire => new Color32(255, 119, 57, 255),
        ElementType.Water => new Color32(108, 201, 255, 255),
        ElementType.Wind => new Color32(143, 235, 155, 255),
        ElementType.Earth => new Color32(252, 188, 78, 255),
        _ => LightSoil
    };

    private static Sprite CreateSprite(System.Func<Vector2, float> density)
    {
        var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                Vector2 point = new Vector2(x + 0.5f, y + 0.5f) / TextureSize;
                pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)(255f * density(point)));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f), TextureSize);
    }

    private static float DustDensity(Vector2 point)
    {
        float body = CloudLobe(point, new Vector2(0.45f, 0.46f), 0.38f);
        float top = CloudLobe(point, new Vector2(0.62f, 0.62f), 0.26f);
        float tail = CloudLobe(point, new Vector2(0.27f, 0.51f), 0.22f);
        return Mathf.Max(body, Mathf.Max(top, tail));
    }

    private static float CloudLobe(Vector2 point, Vector2 center, float radius) =>
        1f - Mathf.SmoothStep(0f, 1f, Vector2.Distance(point, center) / radius);

    private static float SparkDensity(Vector2 point)
    {
        Vector2 center = point - new Vector2(0.5f, 0.5f);
        float diamond = Mathf.Abs(center.x) * 2.15f + Mathf.Abs(center.y) * 2.6f;
        return 1f - Mathf.SmoothStep(0f, 1f, diamond);
    }

    private static float WindDensity(Vector2 point)
    {
        // The center leads the rush while both ends sweep back around the character.
        float span = (point.y - 0.5f) * 2f;
        float curve = 0.79f - 0.63f * span * span;
        float taper = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(span) - 0.52f) / 0.44f);
        float distance = Mathf.Abs(point.x - curve);
        float core = 1f - Mathf.SmoothStep(0f, 1f, distance / 0.088f);
        float glow = 1f - Mathf.SmoothStep(0f, 1f, distance / 0.20f);
        return Mathf.Max(core, glow * 0.32f) * taper;
    }

    private static float WindAuraDensity(Vector2 point)
    {
        float span = (point.y - 0.5f) * 2f;
        float curve = 0.77f - 0.63f * span * span;
        float taper = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(span) - 0.45f) / 0.52f);
        float depth = curve - point.x;
        float edgeGlow = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(depth) / 0.17f);
        // A translucent surface connects the rim to a soft trailing edge.
        float membrane = Mathf.SmoothStep(0f, 1f, depth / 0.075f)
            * (1f - Mathf.SmoothStep(0f, 1f, depth / 0.56f));
        return Mathf.Max(edgeGlow, membrane * 0.81f) * taper;
    }

    private static float ArrowDensity(Vector2 point)
    {
        float span = Mathf.Abs(point.y - 0.5f);
        float edge = 0.85f - span * 1.38f;
        float distance = Mathf.Abs(point.x - edge);
        float line = 1f - Mathf.SmoothStep(0f, 1f, (distance - 0.055f) / 0.09f);
        float chevron = line * (1f - Mathf.SmoothStep(0f, 1f, (span - 0.34f) / 0.09f));
        float dots = Mathf.Max(DirectionDot(point, 0.15f),
            Mathf.Max(DirectionDot(point, 0.32f), DirectionDot(point, 0.49f)));
        return Mathf.Max(chevron, dots);
    }

    private static float DirectionDot(Vector2 point, float x) =>
        1f - Mathf.SmoothStep(0f, 1f,
            (Vector2.Distance(point, new Vector2(x, 0.5f)) - 0.044f) / 0.022f);

    private void OnDestroy()
    {
        ReleaseSprite(dustSprite);
        ReleaseSprite(sparkSprite);
        ReleaseSprite(windSprite);
        ReleaseSprite(arrowSprite);
        ReleaseSprite(auraSprite);
    }

    private static void ReleaseSprite(Sprite sprite)
    {
        if (sprite == null) return;
        Destroy(sprite.texture);
        Destroy(sprite);
    }
}

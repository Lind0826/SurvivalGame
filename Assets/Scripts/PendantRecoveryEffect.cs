using UnityEngine;

[DisallowMultipleComponent]
internal sealed class PendantRecoveryEffect : MonoBehaviour
{
    private readonly SpriteRenderer[] waves = new SpriteRenderer[3];
    private CombatActor actor;
    private Sprite ring;
    private float elapsed;

    private void Awake()
    {
        actor = GetComponent<CombatActor>();
        var body = GetComponentInChildren<SpriteRenderer>();
        ring = CreateRing();
        for (int i = 0; i < waves.Length; i++)
        {
            var wave = new GameObject("Pendant Recovery Wave");
            wave.transform.SetParent(transform, false);
            var renderer = wave.AddComponent<SpriteRenderer>();
            renderer.sprite = ring;
            if (body != null)
            {
                renderer.sortingLayerID = body.sortingLayerID;
                renderer.sortingOrder = body.sortingOrder + i - 1;
            }
            renderer.enabled = false;
            waves[i] = renderer;
        }
    }

    private void LateUpdate()
    {
        var flow = GameFlowManager.Instance;
        var card = actor.Card(EquipmentSlotType.Armor);
        bool visible = Time.timeScale > 0f &&
            (flow == null || flow.currentState == GameFlowManager.FlowState.Playing) &&
            actor.IsIdleForVisual && actor.HasRecoverableResource &&
            card?.equipmentType == EquipmentType.Pendant && card.enhanceLevel > 0;
        int level = visible ? Mathf.Clamp(card.enhanceLevel, 1, 9) : 0;
        int waveCount = (level + 2) / 3;
        elapsed = visible ? Mathf.Repeat(elapsed + Time.deltaTime, 12f) : 0f;

        for (int i = 0; i < waves.Length; i++)
        {
            var wave = waves[i];
            wave.enabled = i < waveCount;
            if (!wave.enabled) continue;

            float phase = Mathf.Repeat(elapsed / 1.2f + (float)i / waveCount, 1f);
            float radiusScale = Mathf.Lerp(1.65f, 1.95f + .035f * level, phase);
            float height = Mathf.Lerp(-.44f, .97f, phase);
            wave.transform.localPosition = Vector3.up * height;
            wave.transform.localScale = new Vector3(radiusScale, radiusScale * Mathf.Lerp(1f, .8f, phase), 1f);
            Color tint = card.element switch
            {
                ElementType.Fire => new Color32(255, 125, 67, 255),
                ElementType.Wind => new Color32(120, 255, 162, 255),
                ElementType.Earth => new Color32(255, 207, 93, 255),
                _ => new Color32(115, 218, 255, 255)
            };
            float appear = Mathf.SmoothStep(0f, 1f, phase / .13f);
            float dissolve = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, 1f, phase));
            tint.a = appear * dissolve * Mathf.Lerp(.52f, 1f, level / 9f);
            wave.color = tint;
        }
    }

    private static Sprite CreateRing()
    {
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[size * size];
        const int streakCount = 64;
        for (int i = 0; i < streakCount; i++)
        {
            float angle = i * 2f * Mathf.PI / streakCount;
            float xCenter = size * (.5f + .41f * Mathf.Cos(angle));
            float yCenter = size * (.46f + .23f * Mathf.Sin(angle));
            float variation = .5f + .5f * Mathf.Sin(i * 2.39996f);
            float length = Mathf.Lerp(6f, 15f, variation);
            for (int y = Mathf.FloorToInt(yCenter - 3f); y < yCenter + length; y++)
            for (int x = Mathf.FloorToInt(xCenter - 4f); x <= xCenter + 4f; x++)
            {
                float along = (y - yCenter) / length;
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.4f, .05f, along)) *
                    (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, 1f, along)));
                float across = x - xCenter;
                float core = Mathf.Exp(-across * across / .8f);
                float glow = Mathf.Exp(-across * across / 5f);
                float alpha = fade * (core * .78f + glow * .22f) * Mathf.Lerp(.48f, 1f, variation);
                int index = y * size + x;
                byte intensity = (byte)Mathf.RoundToInt(alpha * 255f);
                if (intensity > pixels[index].a)
                    pixels[index] = new Color32(255, 255, 255, intensity);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size);
    }

    private void OnDestroy()
    {
        if (ring == null) return;
        Destroy(ring.texture);
        Destroy(ring);
    }
}

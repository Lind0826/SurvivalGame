using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerSprintDust : MonoBehaviour
{
    private const float PuffSpacing = 0.27f;
    private const float PuffLifetime = 0.38f;
    private const int TextureSize = 32;

    private sealed class Puff
    {
        public SpriteRenderer Renderer;
        public Vector2 Position;
        public Vector2 Drift;
        public float Age = PuffLifetime;
        public float Size;
    }

    private readonly Puff[] puffs = new Puff[18];
    private PlayerController player;
    private Sprite sprite;
    private Texture2D texture;
    private Vector2 previousPosition;
    private float remainingDistance;
    private int nextPuff;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        previousPosition = transform.position;
        var character = GetComponentInChildren<SpriteRenderer>();
        sprite = CreateDustSprite();

        for (int i = 0; i < puffs.Length; i++)
        {
            var puffObject = new GameObject("SprintDust");
            puffObject.transform.SetParent(transform, false);
            var renderer = puffObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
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

        if (playing && player.IsSprintingForVisual && distance > 0.001f && distance < 1f)
        {
            Vector2 direction = movement / distance;
            while (remainingDistance <= distance)
            {
                EmitPuff(previousPosition + direction * remainingDistance, direction);
                remainingDistance += PuffSpacing;
            }
            remainingDistance -= distance;
        }
        else if (!playing || !player.IsSprintingForVisual || distance >= 1f)
        {
            remainingDistance = 0f;
        }

        previousPosition = position;
        foreach (Puff puff in puffs)
        {
            if (!puff.Renderer.enabled) continue;

            puff.Age += Time.deltaTime;
            float progress = Mathf.Clamp01(puff.Age / PuffLifetime);
            if (!playing || distance >= 1f || progress >= 1f)
            {
                puff.Renderer.enabled = false;
                continue;
            }

            var visual = puff.Renderer.transform;
            puff.Position += puff.Drift * Time.deltaTime;
            visual.position = puff.Position;
            visual.localScale = Vector3.one * (puff.Size * Mathf.Lerp(1f, 2.25f, progress));
            float fade = Mathf.SmoothStep(1f, 0f, progress);
            puff.Renderer.color = new Color(0.84f, 0.69f, 0.48f, 0.78f * fade);
        }
    }

    private void EmitPuff(Vector2 position, Vector2 direction)
    {
        Puff puff = puffs[nextPuff];
        nextPuff = (nextPuff + 1) % puffs.Length;

        Vector2 sideways = Vector2.Perpendicular(direction);
        float spread = Random.Range(-0.14f, 0.14f);
        puff.Age = 0f;
        puff.Size = Random.Range(0.34f, 0.50f);
        puff.Drift = -direction * Random.Range(0.35f, 0.75f) + sideways * (spread * 2.4f);

        var visual = puff.Renderer.transform;
        puff.Position = position + Vector2.down * 0.46f - direction * 0.27f + sideways * spread;
        visual.position = puff.Position;
        visual.localScale = Vector3.one * puff.Size;
        visual.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        puff.Renderer.enabled = true;
    }

    private Sprite CreateDustSprite()
    {
        texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[TextureSize * TextureSize];

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                Vector2 point = new Vector2((x + 0.5f) / TextureSize, (y + 0.5f) / TextureSize);
                float density = Mathf.Max(
                    CloudLobe(point, new Vector2(0.42f, 0.49f), 0.37f),
                    CloudLobe(point, new Vector2(0.65f, 0.56f), 0.29f));
                density = Mathf.Max(density, CloudLobe(point, new Vector2(0.49f, 0.32f), 0.26f));
                pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)(255f * density));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
    }

    private static float CloudLobe(Vector2 point, Vector2 center, float radius)
    {
        return 1f - Mathf.SmoothStep(0f, 1f, Vector2.Distance(point, center) / radius);
    }

    private void OnDestroy()
    {
        Destroy(sprite);
        Destroy(texture);
    }
}


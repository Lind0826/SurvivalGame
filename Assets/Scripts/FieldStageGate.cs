using TMPro;
using UnityEngine;

public sealed class FieldStageGate : MonoBehaviour
{
    private const float HoldSeconds = 5f;
    private const float ActivationRadius = .85f;
    private SpriteRenderer seal;
    private Material glowMaterial;
    private TextMeshPro countdown;
    private float enteredAt = -1f;
    private int displayedSecond = -1;

    public void Initialize()
    {
        seal = gameObject.AddComponent<SpriteRenderer>();
        seal.sprite = CreateSealGlow();
        seal.sortingOrder = -2;

        var additive = Resources.Load<Shader>("SprintAdditive");
        if (additive != null)
        {
            glowMaterial = new Material(additive);
            seal.sharedMaterial = glowMaterial;
        }

        countdown = new GameObject("Countdown").AddComponent<TextMeshPro>();
        countdown.transform.SetParent(transform, false);
        countdown.transform.localPosition = Vector3.up * 1.08f;
        countdown.alignment = TextAlignmentOptions.Center;
        countdown.fontSize = 3f;
        countdown.color = new Color(1f, .87f, .61f);
        countdown.sortingLayerID = SortingLayer.NameToID("Layer 2");
        countdown.sortingOrder = 10;
        countdown.enabled = false;
    }

    public bool Tick(Vector2 playerPosition)
    {
        Vector2 offset = playerPosition - (Vector2)transform.position;
        bool standing = offset.sqrMagnitude <= ActivationRadius * ActivationRadius;
        if (!standing)
            enteredAt = displayedSecond = -1;
        else if (enteredAt < 0f)
            enteredAt = Time.time;

        float remaining = enteredAt < 0f ? HoldSeconds : HoldSeconds - (Time.time - enteredAt);
        int seconds = standing ? Mathf.CeilToInt(Mathf.Max(0f, remaining)) : -1;
        countdown.enabled = standing;
        if (standing && seconds != displayedSecond)
        {
            displayedSecond = seconds;
            countdown.text = $"{seconds}s";
        }

        float pulse = .5f + .5f * Mathf.Sin(Time.time * 1.8f);
        seal.color = new Color(1f, 1f, 1f, standing ? .96f : Mathf.Lerp(.68f, .85f, pulse));
        return standing && remaining <= 0f;
    }

    private void OnDisable()
    {
        enteredAt = displayedSecond = -1;
        if (countdown != null) countdown.enabled = false;
    }

    private void OnDestroy()
    {
        if (seal != null && seal.sprite != null)
        {
            Destroy(seal.sprite.texture);
            Destroy(seal.sprite);
        }
        if (glowMaterial != null) Destroy(glowMaterial);
    }

    private static float SealDistance(Vector2 point)
    {
        float radius = point.magnitude;
        float distance = Mathf.Min(Mathf.Abs(radius - .79f), Mathf.Abs(radius - .73f));
        distance = Mathf.Min(distance, Mathf.Abs(radius - .55f));
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.PI / 6f + i * Mathf.PI / 3f;
            float b = a + 2f * Mathf.PI / 3f;
            var start = .55f * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var end = .55f * new Vector2(Mathf.Cos(b), Mathf.Sin(b));
            Vector2 side = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(point - start, side) / side.sqrMagnitude);
            distance = Mathf.Min(distance, (point - start - t * side).magnitude);
            var rune = .645f * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            distance = Mathf.Min(distance, Mathf.Abs((point - rune).magnitude - .016f));
        }
        distance = Mathf.Min(distance, Mathf.Abs(Mathf.Abs(point.x) + Mathf.Abs(point.y) - .13f) * .7071f);
        return distance;
    }

    private static Sprite CreateSealGlow()
    {
        const int size = 160;
        const float extent = 1.62f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[size * size];
        var amber = new Color(1f, .40f, .075f);
        var gold = new Color(1f, .86f, .46f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var point = new Vector2(
                ((x + .5f) * 2f / size - 1f) * extent,
                ((y + .5f) * 2f / size - 1f) * extent);
            float radius = point.magnitude;
            float lineDistance = SealDistance(point);
            float ink = 1f - Mathf.SmoothStep(0f, 1f, (lineDistance - .006f) / .025f);
            float lineGlow = .31f * Mathf.Exp(-lineDistance * 15f);
            float groundGlow = .32f * Mathf.Exp(-radius * radius * 1.45f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, (radius - .92f) / .64f);
            Color color = Color.Lerp(amber, gold, ink);
            color.a = Mathf.Clamp01((ink * .75f + lineGlow + groundGlow) * fade);
            pixels[y * size + x] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size / (extent * 2f));
    }
}

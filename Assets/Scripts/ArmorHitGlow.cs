using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(500)]
public sealed class ArmorHitGlow : MonoBehaviour
{
    SpriteRenderer body;
    readonly Dictionary<SpriteRenderer, MeshRenderer> parts = new();
    readonly MaterialPropertyBlock props = new();
    Material material;
    float start, duration, tier, strength;
    Color tint;

    public static void Play(CombatActor actor, EquipmentCard armor)
    {
        if (armor == null || armor.equipmentType != EquipmentType.Armor || armor.enhanceLevel < 1) return;
        if (!actor.TryGetComponent(out ArmorHitGlow fx))
            fx = actor.gameObject.AddComponent<ArmorHitGlow>();
        if (!fx.body)
        {
            var hero = actor.GetComponentInChildren<Lind.CapeHero.CapeHeroFacing>();
            fx.body = hero ? hero.GetComponent<SpriteRenderer>() : actor.GetComponentInChildren<SpriteRenderer>();
            if (!fx.body) { fx.enabled = false; return; }
        }
        if (!fx.material)
        {
            var shader = Resources.Load<Shader>("ArmorHitGlow");
            if (!shader) { fx.enabled = false; return; }
            fx.material = new Material(shader);
        }
        int level = Mathf.Min(9, armor.enhanceLevel);
        fx.tier = 1 + (level - 1) / 3;
        fx.strength = (level - 1) / 8f;
        fx.duration = .32f + .26f * fx.strength;
        fx.tint = CircleCastFx.WeaponColor(armor.element);
        fx.start = Time.time;
        fx.enabled = true;
    }

    void LateUpdate()
    {
        float t = (Time.time - start) / duration;
        if (!body || t >= 1) { enabled = false; return; }
        var bounds = body.bounds;
        foreach (Transform child in body.transform)
        {
            if (child.name is "Cast head" or "Cast torso" or "Cast left" &&
                child.TryGetComponent(out SpriteRenderer part) && part.enabled && part.gameObject.activeInHierarchy && part.sprite)
            {
                bounds.Encapsulate(part.bounds);
                EnsurePart(part);
            }
        }
        EnsurePart(body);
        props.SetVector("_Center", bounds.center);
        props.SetVector("_Pulse", new Vector4(t, tier, strength, bounds.size.y));
        props.SetColor("_Tint", tint);
        foreach (var pair in parts)
        {
            var src = pair.Key;
            var rim = pair.Value;
            if (!rim) continue;
            rim.enabled = src && src.enabled && src.gameObject.activeInHierarchy && src.sprite;
            if (!rim.enabled) continue;
            var sprite = src.sprite;
            var b = sprite.bounds;
            var c = b.center;
            if (src.flipX) c.x *= -1;
            if (src.flipY) c.y *= -1;
            rim.transform.localPosition = c;
            float pad = bounds.size.y * .06f;
            Vector3 scale = src.transform.lossyScale;
            float x = 1 + 2 * pad / Mathf.Max(.001f, b.size.x * Mathf.Abs(scale.x));
            float y = 1 + 2 * pad / Mathf.Max(.001f, b.size.y * Mathf.Abs(scale.y));
            rim.transform.localScale = new Vector3(b.size.x*x, b.size.y*y, 1);
            rim.sortingLayerID = body.sortingLayerID;
            rim.sortingOrder = body.sortingOrder - 1;
            props.SetTexture("_MainTex", sprite.texture);
            props.SetVector("_Rect", UnityEngine.Sprites.DataUtility.GetOuterUV(sprite));
            props.SetVector("_Mapping", new Vector4(src.flipX ? -x : x, src.flipY ? -y : y,
                pad / (x*b.size.x*Mathf.Max(.001f, Mathf.Abs(scale.x))),
                pad / (y*b.size.y*Mathf.Max(.001f, Mathf.Abs(scale.y)))));
            rim.SetPropertyBlock(props);
        }
    }

    void EnsurePart(SpriteRenderer src)
    {
        if (parts.ContainsKey(src)) return;
        var go = new GameObject("Armor rim") { layer = src.gameObject.layer };
        go.transform.SetParent(src.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        parts.Add(src, renderer);
    }

    void OnDisable()
    {
        foreach (var rim in parts.Values) if (rim) rim.enabled = false;
    }

    void OnDestroy()
    {
        foreach (var rim in parts.Values) if (rim) Destroy(rim.gameObject);
        if (material) Destroy(material);
    }
}


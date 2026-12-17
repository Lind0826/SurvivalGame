using UnityEngine;

public sealed class ShieldGuardFx : MonoBehaviour
{
    Material material;
    MeshRenderer surface;
    Vector2 direction;
    float started, duration, size;

    public static void Play(CombatActor actor, EquipmentCard card, Vector2 facing)
    {
        if (card == null || card.equipmentType != EquipmentType.Shield || card.enhanceLevel < 1) return;
        if (!actor.TryGetComponent(out ShieldGuardFx fx))
            fx = actor.gameObject.AddComponent<ShieldGuardFx>();
        if (!fx.surface)
        {
            var shader = Resources.Load<Shader>("ShieldGuardFx");
            if (!shader) { fx.enabled = false; return; }
            var hero = actor.GetComponentInChildren<Lind.CapeHero.CapeHeroFacing>();
            var body = hero ? hero.GetComponent<SpriteRenderer>() : actor.GetComponentInChildren<SpriteRenderer>();
            var go = new GameObject("Guard flash") { layer = body ? body.gameObject.layer : actor.gameObject.layer };
            go.transform.SetParent(actor.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            fx.surface = go.AddComponent<MeshRenderer>();
            fx.surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fx.surface.receiveShadows = false;
            fx.material = new Material(shader);
            fx.surface.sharedMaterial = fx.material;
            if (body)
            {
                fx.surface.sortingLayerID = body.sortingLayerID;
                fx.surface.sortingOrder = body.sortingOrder + 4;
            }
        }
        int level = Mathf.Min(9, card.enhanceLevel);
        int tier = 1 + (level - 1) / 3;
        fx.direction = facing.sqrMagnitude > .001f ? facing.normalized : Vector2.down;
        fx.started = Time.time;
        fx.duration = .34f + .025f * level;
        fx.size = 1.45f + .045f * level;
        fx.material.SetColor("_Tint", CircleCastFx.WeaponColor(card.element));
        fx.material.SetFloat("_Tier", tier);
        fx.material.SetFloat("_Symbol", card.element switch {
            ElementType.Fire => 1, ElementType.Water => 2, ElementType.Wind => 3,
            ElementType.Earth => 4, _ => 0
        });
        fx.enabled = true;
        fx.surface.enabled = true;
        fx.LateUpdate();
    }

    void LateUpdate()
    {
        float t = (Time.time - started) / duration;
        if (t >= 1 || !surface) { enabled = false; return; }
        float pop = 1 - Mathf.Pow(1 - Mathf.Clamp01(t * 5), 3);
        var tr = surface.transform;
        tr.position = transform.position + (Vector3)direction * (.52f + .16f * pop);
        tr.rotation = Quaternion.Euler(0, 0, direction.x * 10);
        var scale = transform.lossyScale;
        float width = size * (.72f + .28f * pop + .09f * t);
        tr.localScale = new Vector3(width * (1 - .18f * Mathf.Abs(direction.x)) / Mathf.Max(.001f, Mathf.Abs(scale.x)),
            width / Mathf.Max(.001f, Mathf.Abs(scale.y)), 1);
        material.SetFloat("_Age", t);
    }

    void OnDisable() { if (surface) surface.enabled = false; }
    void OnDestroy()
    {
        if (surface) Destroy(surface.gameObject);
        if (material) Destroy(material);
    }
}

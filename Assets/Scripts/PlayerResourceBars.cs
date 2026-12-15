using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerResourceBars : MonoBehaviour
{
    private Canvas canvas;
    private CombatActor player;
    private FieldDropObject monster;
    private SpriteRenderer monsterBody;
    private RectTransform recentLoss;
    private float trail, holdUntil, nextStack;
    private int stack;
    private RectTransform healthFill;
    private RectTransform manaFill;
    private RectTransform staminaFill;

    private void Awake()
    {
        player = GetComponent<CombatActor>();
        if (player == null)
        {
            monster = GetComponent<FieldDropObject>();
            monsterBody = GetComponentInChildren<SpriteRenderer>();
        }

        var panel = new GameObject("PlayerResourceBars", typeof(RectTransform), typeof(Canvas));
        canvas = panel.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;
        canvas.sortingLayerName = "Layer 2";
        canvas.enabled = false;

        var rect = (RectTransform)panel.transform;
        rect.SetParent(transform, false);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(124f, 29f);
        rect.localScale = Vector3.one * 0.01f;
        rect.localPosition = new Vector3(0f, -0.60f, 0f);

        healthFill = AddBar(rect, "Health", 0f, 9f, new Color32(238, 81, 83, 255));
        recentLoss = AddImage((RectTransform)healthFill.parent, "RecentLoss", new Color32(255,220,85,255));
        recentLoss.SetAsFirstSibling();
        recentLoss.anchorMin = Vector2.zero;
        recentLoss.anchorMax = Vector2.one;
        recentLoss.offsetMin = new Vector2(2f,2f);
        recentLoss.offsetMax = new Vector2(-2f,-2f);
        if (monster != null)
        {
            rect.sizeDelta = new Vector2(124f,9f);
            var scale = transform.lossyScale;
            rect.localScale = new Vector3(.01f / Mathf.Max(.001f,Mathf.Abs(scale.x)),
                .01f / Mathf.Max(.001f,Mathf.Abs(scale.y)),1);
            float bottom = monsterBody != null ? monsterBody.bounds.min.y : transform.position.y - .6f;
            rect.position = new Vector3(transform.position.x,bottom-.05f,transform.position.z);
            return;
        }
        manaFill = AddBar(rect, "Mana", 11f, 8f, new Color32(83, 170, 255, 255));
        staminaFill = AddBar(rect, "Stamina", 21f, 8f, new Color32(104, 216, 117, 255));
    }

    private void LateUpdate()
    {
        var flow = GameFlowManager.Instance;
        bool showMonsterBar = monster != null && monster.isActiveAndEnabled &&
            (!monster.IsBoss || !TryGetComponent<DragonBossCombat>(out _));
        canvas.enabled = (player != null ? player.isActiveAndEnabled : showMonsterBar) &&
            (flow == null || flow.currentState == GameFlowManager.FlowState.Playing);
        if (!canvas.enabled) return;

        float hp = player != null ? player.HealthRatio : monster.HealthRatio;
        if (Time.time >= holdUntil) trail = Mathf.MoveTowards(trail,hp,Time.deltaTime * 1.8f);
        trail = Mathf.Max(trail,hp);
        SetFill(recentLoss,trail);
        SetFill(healthFill, hp);
        if (player == null) return;
        SetFill(manaFill, player.ManaRatio);
        SetFill(staminaFill, player.StaminaRatio);
    }

    public void ShowDamage(float amount, float before, bool critical)
    {
        trail = Mathf.Max(before,trail);
        holdUntil = Time.time + .12f;
        stack = Time.time < nextStack ? (stack + 1) % 3 : 0;
        nextStack = Time.time + .38f;
        float top = monsterBody != null ? monsterBody.bounds.max.y : transform.position.y + 1.06f;
        Vector3 origin = new Vector3(transform.position.x,top+.18f+stack*.24f,transform.position.z);
        DamageDigits.Show(origin,amount,critical);
    }

    private static RectTransform AddBar(RectTransform parent, string name, float top, float height, Color fillColor)
    {
        RectTransform track = AddImage(parent, name, new Color32(24, 20, 24, 235));
        track.anchorMin = track.anchorMax = new Vector2(0f, 1f);
        track.pivot = new Vector2(0f, 1f);
        track.anchoredPosition = new Vector2(0f, -top);
        track.sizeDelta = new Vector2(parent.rect.width, height);

        RectTransform fill = AddImage(track, "Fill", fillColor);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(2f, 2f);
        fill.offsetMax = new Vector2(-2f, -2f);
        return fill;
    }

    private static RectTransform AddImage(RectTransform parent, string name, Color color)
    {
        var imageObject = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var image = imageObject.GetComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = false;
        image.rectTransform.SetParent(parent, false);
        return image.rectTransform;
    }

    private static void SetFill(RectTransform fill, float ratio)
    {
        bool hasResource = ratio > 0f;
        if (fill.gameObject.activeSelf != hasResource)
            fill.gameObject.SetActive(hasResource);

        if (hasResource)
        {
            fill.anchorMax = new Vector2(ratio, 1f);
            fill.offsetMax = new Vector2(2f - 4f * ratio, -2f);
        }
    }
}


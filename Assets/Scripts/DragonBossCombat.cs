using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class DragonBossCombat : MonoBehaviour, IResettable
{
    private enum Attack { Swipe, Stomp, Breath }
    private const float SizeMultiplier = 2f;
    private const float SwipeAngle = 58f;
    private const float SwipeReach = 3.1f * SizeMultiplier;
    private const float StompRadius = 1.75f * SizeMultiplier;
    private const float BreathReach = 15f * SizeMultiplier;
    private const int FrameSize = 480;
    private const int ArcSegments = 32;
    private const float PixelsPerUnit = 80f;
    private SpriteRenderer body;
    private Rigidbody2D rigidbody2d;
    private FieldDropObject health;
    private PlayerController player;
    private Collider2D playerCollider;
    private readonly Sprite[,] poses = new Sprite[4, 4];
    private LineRenderer attackMark;
    private Material markMaterial;
    private Transform mouth;
    private CircleCastFx breathCharge;
    private GameObject healthHud;
    private Image healthFill;
    private TextMeshProUGUI healthLabel;
    private float shownHealth = -1f;
    private Attack attack;
    private Vector2 facing = Vector2.left;
    private Vector2 impact, shotDirection;
    private float windup, windupDuration, recovery, recoveryDuration, readyIn;
    private int closeAttacks;
    private bool walking;
    private float stride;

    public void Initialize(SpriteRenderer renderer, Texture2D atlas)
    {
        body = renderer;
        rigidbody2d = GetComponent<Rigidbody2D>();
        health = GetComponent<FieldDropObject>();
        if (TryGetComponent<CircleCollider2D>(out var hitbox)) hitbox.radius = 1.02f * SizeMultiplier;
        for (int row = 0; row < 4; row++)
        for (int col = 0; col < 4; col++)
        {
            var rect = new Rect(col * FrameSize, (3 - row) * FrameSize, FrameSize, FrameSize);
            poses[row, col] = Sprite.Create(atlas, rect, new Vector2(.5f, .29f),
                PixelsPerUnit / SizeMultiplier, 0, SpriteMeshType.FullRect);
        }

        mouth = new GameObject("Dragon Mouth").transform;
        mouth.SetParent(transform, false);
        attackMark = new GameObject("Attack Area").AddComponent<LineRenderer>();
        attackMark.transform.SetParent(transform, false);
        markMaterial = new Material(Shader.Find("Sprites/Default"));
        attackMark.sharedMaterial = markMaterial;
        attackMark.useWorldSpace = true;
        attackMark.numCornerVertices = 3;
        attackMark.numCapVertices = 3;
        attackMark.sortingOrder = -1;
        attackMark.enabled = false;
        body.sprite = poses[2, 0];
        body.flipX = true;
        BuildHealthHud();
        ResetState();
    }

    private bool InBattle => GameFlowManager.Instance == null ||
        (GameFlowManager.Instance.currentState == GameFlowManager.FlowState.Playing &&
         GameFlowManager.Instance.IsFieldBossStage);

    public void ResetState()
    {
        windup = recovery = stride = 0f;
        readyIn = 1.05f;
        closeAttacks = 0;
        facing = Vector2.left;
        walking = false;
        shownHealth = -1f;
        CancelMarks();
    }

    private void FixedUpdate()
    {
        if (body == null) return;
        walking = false;
        if (!InBattle)
        {
            rigidbody2d.linearVelocity = Vector2.zero;
            windup = recovery = 0f;
            CancelMarks();
            return;
        }

        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.TryGetComponent(out playerCollider);
        }
        if (player == null || player.HealthRatio <= 0f)
        {
            rigidbody2d.linearVelocity = Vector2.zero;
            return;
        }

        float dt = Time.fixedDeltaTime;
        if (windup > 0f)
        {
            rigidbody2d.linearVelocity = Vector2.zero;
            windup -= dt;
            if (windup <= 0f)
            {
                windup = 0f;
                ResolveAttack();
            }
            return;
        }

        if (recovery > 0f)
        {
            recovery -= dt;
            rigidbody2d.linearVelocity = Vector2.zero;
            if (recovery <= 0f) CancelMarks();
            return;
        }

        readyIn -= dt;
        Vector2 toPlayer = (Vector2)player.transform.position - rigidbody2d.position;
        float distance = toPlayer.magnitude;
        if (distance > .01f) facing = toPlayer / distance;
        if (readyIn <= 0f && distance <= BreathReach)
        {
            BeginAttack(distance <= SwipeReach ? (closeAttacks++ % 2 == 0 ? Attack.Swipe : Attack.Stomp) : Attack.Breath);
            rigidbody2d.linearVelocity = Vector2.zero;
            return;
        }

        walking = distance > 2.55f * SizeMultiplier;
        rigidbody2d.linearVelocity = walking ? facing * 2.35f : Vector2.zero;
    }

    private void BeginAttack(Attack next)
    {
        attack = next;
        Vector2 origin = rigidbody2d.position;
        int row = FacingRow();
        float side = facing.x < 0f ? -1f : 1f;
        // Stomp frame: the active claw in the new atlas is left or right of the body pivot.
        Vector2 clawOffset = row switch
        {
            0 => new Vector2(1.03f, -.55f),
            1 => new Vector2(1.40f * side, -.55f),
            2 => new Vector2(1.60f * side, -.40f),
            _ => new Vector2(.65f, 1.35f)
        };
        impact = origin + clawOffset * SizeMultiplier;
        windupDuration = next == Attack.Swipe ? .48f : next == Attack.Stomp ? .84f : 1.12f;
        recoveryDuration = next == Attack.Swipe ? .52f : next == Attack.Stomp ? .82f : .74f;
        windup = windupDuration;
        if (attack == Attack.Breath)
        {
            Vector2 mouthOffset = row switch
            {
                0 => new Vector2(0f, .86f),
                1 => new Vector2(.98f * side, .94f),
                2 => new Vector2(1.88f * side, 1.40f),
                _ => new Vector2(.32f * facing.x, 2.03f)
            };
            mouth.position = origin + mouthOffset * SizeMultiplier;
            Vector2 toTarget = (Vector2)player.transform.position - (Vector2)mouth.position;
            shotDirection = toTarget.sqrMagnitude > .01f ? toTarget.normalized : facing;
            breathCharge = CircleCastFx.ChargeAt(mouth, windupDuration, ElementType.Fire);
        }
        DrawAttackMark(origin);
    }

    private void DrawAttackMark(Vector2 origin)
    {
        attackMark.enabled = true;
        attackMark.loop = attack != Attack.Breath;
        attackMark.widthMultiplier = (attack == Attack.Breath ? .055f : .075f) * SizeMultiplier;
        if (attack == Attack.Breath)
        {
            attackMark.positionCount = 2;
            attackMark.SetPosition(0, mouth.position);
            attackMark.SetPosition(1, (Vector2)mouth.position + shotDirection * BreathReach);
            return;
        }

        attackMark.positionCount = ArcSegments + (attack == Attack.Swipe ? 2 : 0);
        if (attack == Attack.Stomp)
        {
            for (int i = 0; i < ArcSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / ArcSegments);
                attackMark.SetPosition(i, impact + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * StompRadius);
            }
            return;
        }

        attackMark.SetPosition(0, origin);
        for (int i = 0; i <= ArcSegments; i++)
        {
            float angle = Mathf.Lerp(-SwipeAngle, SwipeAngle, i / (float)ArcSegments);
            Vector2 ray = Quaternion.Euler(0f, 0f, angle) * facing;
            attackMark.SetPosition(i + 1, origin + ray * SwipeReach);
        }
    }

    private void ResolveAttack()
    {
        recovery = recoveryDuration;
        readyIn = attack == Attack.Breath ? 1.25f : .55f;
        if (attack == Attack.Stomp)
        {
            CircleCastFx.Wave(impact, StompRadius, ElementType.Earth);
            Vector2 contact = playerCollider != null ? playerCollider.ClosestPoint(impact) : player.transform.position;
            if ((contact - impact).sqrMagnitude <= StompRadius * StompRadius)
                HitPlayer(32f, ((Vector2)player.transform.position - impact).normalized, 7f);
        }
        else if (attack == Attack.Swipe)
        {
            Vector2 offset = (Vector2)player.transform.position - rigidbody2d.position;
            if (offset.sqrMagnitude <= SwipeReach * SwipeReach &&
                Vector2.Dot(offset.normalized, facing) >= Mathf.Cos(SwipeAngle * Mathf.Deg2Rad))
            {
                CircleCastFx.WeaponHit(player.transform.position, ElementType.Fire, 2);
                HitPlayer(25f, facing, 6f);
            }
        }
        else
        {
            CancelMarks();
            GameObject prefab = player.MagicProjectilePrefab;
            if (prefab == null) return;
            var shot = Instantiate(prefab, mouth.position, Quaternion.identity);
            if (!shot.TryGetComponent<Projectile>(out var projectile))
            {
                Destroy(shot);
                return;
            }
            shot.transform.localScale *= 1.12f * SizeMultiplier;
            const float breathSpeed = 10.5f;
            projectile.InitEnemyMagic(gameObject, 28f, shotDirection * breathSpeed);
            Destroy(shot, BreathReach / breathSpeed);
            CircleCastFx.Launch(shot, mouth.position, shotDirection, ElementType.Fire);
        }
    }

    private void HitPlayer(float amount, Vector2 knockbackDirection, float force)
    {
        bool canBeHit = player.HealthRatio > 0f && !player.IsInvulnerable;
        player.TakeDamage(amount, isRanged: false);
        if (canBeHit && player.HealthRatio > 0f)
            player.ApplyKnockback(knockbackDirection, force, isRanged: false);
    }

    private void LateUpdate()
    {
        if (body == null) return;
        UpdateHealthHud();

        int row = FacingRow();

        stride = walking ? Mathf.Repeat(stride + Time.deltaTime * 2.1f, 1f) : 0f;
        bool impactFrame = recovery > recoveryDuration * .42f;
        int frame = impactFrame ? (attack == Attack.Stomp ? 3 : 2) : stride >= .5f ? 1 : 0;
        if (windup > 0f && attack == Attack.Stomp && windup < windupDuration * .27f)
            frame = 1;
        body.sprite = poses[row, frame];
        body.flipX = (row == 1 || row == 2) && facing.x < 0f;

        float preparation = windup > 0f ? 1f - windup / windupDuration : 0f;
        float recoil = recoveryDuration > 0f ? Mathf.Max(0f, recovery / recoveryDuration) : 0f;
        if (attackMark.enabled)
        {
            float alpha = windup > 0f ? Mathf.Lerp(.35f, .91f, preparation) : .65f * recoil;
            Color color = windup > 0f ? new Color(1f, .33f, .10f, alpha) : new Color(1f, .83f, .39f, alpha);
            attackMark.startColor = attackMark.endColor = color;
        }
    }

    private int FacingRow()
    {
        if (facing.y > .62f) return 3;
        if (facing.y < -.62f && Mathf.Abs(facing.x) < .48f) return 0;
        return facing.y < -.34f ? 1 : 2;
    }

    private void BuildHealthHud()
    {
        healthHud = new GameObject("Dragon Boss HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = healthHud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        var scaler = healthHud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;

        var frame = CreateRect("Health Frame", healthHud.transform, new Vector2(.27f, 1f), new Vector2(.73f, 1f),
            new Vector2(0f, -83f), new Vector2(0f, -28f));
        AddImage(frame, new Color32(143, 102, 59, 255));
        var inner = CreateRect("Track", frame, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
        AddImage(inner, new Color32(34, 23, 26, 250));
        var fill = CreateRect("Health", inner, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        healthFill = AddImage(fill, new Color32(205, 58, 49, 255));
        var label = CreateRect("Boss Name and Health", frame, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        healthLabel = label.gameObject.AddComponent<TextMeshProUGUI>();
        healthLabel.alignment = TextAlignmentOptions.Center;
        healthLabel.color = new Color32(255, 233, 193, 255);
        healthLabel.fontSize = 29f;
        healthLabel.raycastTarget = false;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 min, Vector2 max,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    private static Image AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void UpdateHealthHud()
    {
        bool visible = InBattle && !health.IsDefeated;
        if (healthHud.activeSelf != visible) healthHud.SetActive(visible);
        float ratio = health.HealthRatio;
        if (!visible || shownHealth == ratio) return;
        shownHealth = ratio;
        healthFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
        healthLabel.text = $"EMBER WYRM     {Mathf.CeilToInt(health.CurrentHealth):N0} / {Mathf.CeilToInt(health.MaxHealth):N0}";
    }

    private void CancelMarks()
    {
        if (attackMark != null) attackMark.enabled = false;
        if (breathCharge == null) return;
        breathCharge.gameObject.SetActive(false);
        Destroy(breathCharge.gameObject);
        breathCharge = null;
    }

    private void OnDisable()
    {
        CancelMarks();
        if (healthHud != null) healthHud.SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (var sprite in poses)
            if (sprite != null) Destroy(sprite);
        if (markMaterial != null) Destroy(markMaterial);
        if (healthHud != null) Destroy(healthHud);
    }
}




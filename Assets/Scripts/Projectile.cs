using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float damage = 25f;

    [Header("몬스터 화살 넉백 설정")]
    [SerializeField] private bool enableEnemyArrowKnockback = true;
    [SerializeField, Min(0f)] private float enemyArrowKnockbackForce = 5f;

    private GameObject owner;
    private bool fromBot;
    private ElementType impactElement;
    private bool weaponAttack;
    private int impactLevel;
    private float extraCritical;

    private Rigidbody2D rb;
    private bool targetsPlayerOnly;
    private bool consumed;

    private Transform spinningDagger;
    private static Sprite fireballOrb;
    private SpriteRenderer fireballVisual;
    private Vector3 fireballOffset;
    private float fireballTime;

    // 투사체 상태 효과
    private float knockbackForce;
    private float slowMultiplier = 1f;
    private float slowDuration;

    private void Awake()
    {
        TryGetComponent(out rb);

        // 모든 투사체에 연속 충돌 감지 적용
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;
        }
    }

    public void SetWeaponImpact(EquipmentCard weapon)
    {
        impactElement = weapon?.element ?? ElementType.None;
        impactLevel = weapon?.enhanceLevel ?? 0;
        weaponAttack = true;

        extraCritical =
            weapon?.equipmentType is EquipmentType.Staff or EquipmentType.Bow
            ? weapon.GetBonus().criticalDamage : 0f;
    }

    public void UseCasterFireball(Vector3 hand)
    {
        if (fireballVisual != null || !TryGetComponent<SpriteRenderer>(out var original))
            return;

        fireballOrb ??= CreateFireballOrb();
        var child = new GameObject("FlyingFireball");
        child.transform.SetParent(transform, false);

        fireballVisual = child.AddComponent<SpriteRenderer>();
        fireballVisual.sharedMaterial = original.sharedMaterial;
        fireballVisual.sortingLayerID = original.sortingLayerID;
        fireballVisual.sortingOrder = original.sortingOrder;
        fireballVisual.sprite = fireballOrb;

        original.enabled = false;

        fireballOffset = transform.InverseTransformPoint(hand);
        child.transform.localPosition = fireballOffset;
    }

    private static Sprite CreateFireballOrb()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 uv = new Vector2(x + .5f, y + .5f) * (2f / size) - Vector2.one;
            float radius = uv.magnitude;
            Color color = Color.Lerp(new Color32(255, 249, 193, 255),
                new Color32(255, 63, 15, 255), Mathf.SmoothStep(0f, 1f, radius / .68f));
            color.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.46f, 1f, radius));
            pixels[y * size + x] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100f);
    }

    // 일반 원거리 공격
    public void Init(
        GameObject shooter,
        float customDamage = -1f,
        float knockback = 0f)
    {
        owner = shooter;

        fromBot = shooter != null &&
            shooter.TryGetComponent<EnemyBotController>(out _);

        if (customDamage > 0f)
            damage = customDamage;

        knockbackForce = knockback;
    }

    // 마법진 스킬
    public void InitMagic(
        GameObject shooter,
        float magicDamage,
        float knockback,
        float slowMul,
        float slowDur)
    {
        owner = shooter;

        fromBot = shooter != null &&
            shooter.TryGetComponent<EnemyBotController>(out _);

        damage = magicDamage;
        knockbackForce = knockback;
        slowMultiplier = slowMul;
        slowDuration = slowDur;
    }

    // 몬스터 마법 투사체
    public void InitEnemyMagic(
        GameObject shooter,
        float magicDamage,
        Vector2 velocity)
    {
        Init(shooter, magicDamage);

        targetsPlayerOnly = true;

        if (rb != null)
        {
            rb.gravityScale = 0f;

            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            rb.linearVelocity = velocity;
        }

        // 시간에 따른 소멸 제거
    }

    // 도플갱어 전용 화염구
    public void InitEnemyFireball(
        GameObject shooter,
        float fireballDamage,
        Vector2 velocity,
        Vector3 handPosition,
        float lifeTime = 2f)
    {
        Init(shooter, fireballDamage, 0f);

        targetsPlayerOnly = true;

        UseCasterFireball(handPosition);

        if (rb != null)
        {
            rb.gravityScale = 0f;

            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            rb.linearVelocity = velocity;
        }

        // 기존 호출 코드와의 호환성을 위해
        // lifeTime 매개변수는 유지하지만 사용하지 않음
    }

    // 몬스터 화살
    public void InitEnemyArrow(
        GameObject shooter,
        float arrowDamage,
        Vector2 velocity,
        Sprite arrowSprite,
        int sortingOrder)
    {
        Init(
            shooter,
            arrowDamage,
            enableEnemyArrowKnockback
                ? enemyArrowKnockbackForce
                : 0f
        );

        targetsPlayerOnly = true;

        if (TryGetComponent(out SpriteRenderer visual))
        {
            visual.sprite = arrowSprite;
            visual.color = Color.white;
            visual.sortingOrder = sortingOrder;
        }

        if (TryGetComponent(out CircleCollider2D hitbox))
        {
            hitbox.radius = 0.12f;
        }

        if (rb != null)
        {
            rb.gravityScale = 0f;

            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            rb.linearVelocity = velocity;
        }

        // 시간에 따른 소멸 제거
    }

    public void UseSpinningDagger(Sprite dagger)
    {
        if (TryGetComponent(out SpriteRenderer original))
        {
            var visual = new GameObject("SpinningDagger");
            visual.transform.SetParent(transform, false);

            var blade = visual.AddComponent<SpriteRenderer>();

            blade.sprite = dagger;
            blade.sharedMaterial = original.sharedMaterial;
            blade.sortingLayerID = original.sortingLayerID;

            blade.sortingOrder =
                Mathf.Max(original.sortingOrder, 12);

            original.enabled = false;
            spinningDagger = visual.transform;
        }

        if (TryGetComponent(out CircleCollider2D hitbox))
            hitbox.radius = 0.20f;

        if (rb != null)
        {
            rb.gravityScale = 0f;

            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;
        }
    }

    private void Update()
    {
        // 전투가 종료되면 모든 투사체 제거
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.currentState !=
            GameFlowManager.FlowState.Playing)
        {
            RemoveProjectile();
            return;
        }

        // 화염구 애니메이션
        if (fireballVisual != null)
        {
            fireballTime += Time.deltaTime;

            float pulse = 1f + .08f * Mathf.Sin(fireballTime * 27f);
            fireballVisual.transform.localScale = Vector3.one * pulse;

            fireballVisual.transform.localPosition =
                Vector3.Lerp(
                    fireballOffset,
                    Vector3.zero,
                    fireballTime / .12f
                );
        }

        // 단검 회전 애니메이션
        if (spinningDagger != null)
        {
            spinningDagger.Rotate(
                0f, 0f, -1080f * Time.deltaTime
            );
        }
    }

    // 투사체 공통 제거 처리
    private void RemoveProjectile()
    {
        if (consumed)
            return;

        consumed = true;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    // 벽 및 고정 장애물 확인
    private bool IsSolidObstacle(Collider2D other)
    {
        return !other.isTrigger &&
               (other.attachedRigidbody == null ||
                other.attachedRigidbody.bodyType ==
                RigidbodyType2D.Static);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.collider);
    }

    private void HandleHit(Collider2D other)
    {
        if (consumed)
            return;

        // 전투 중이 아니면 피해를 주지 않고 제거
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.currentState !=
            GameFlowManager.FlowState.Playing)
        {
            RemoveProjectile();
            return;
        }

        // 발사자 본인 및 자식 Collider 무시
        if (owner != null &&
            (other.gameObject == owner ||
             other.transform.IsChildOf(owner.transform)))
        {
            return;
        }

        // 도플갱어끼리 공격하지 않음
        if (fromBot &&
            other.GetComponentInParent<EnemyBotController>() != null)
        {
            return;
        }

        // 몬스터 전용 원거리 공격
        if (targetsPlayerOnly)
        {
            if (other.TryGetComponent(out PlayerController target))
            {
                target.TakeDamage(damage, isRanged: true);

                ApplyStatus(other);

                RemoveProjectile();
            }
            else if (IsSolidObstacle(other))
            {
                RemoveProjectile();
            }

            return;
        }

        // 일반 원거리 공격
        Vector2 contact =
            other.ClosestPoint(transform.position);

        bool showImpact;

        if (other.TryGetComponent<CombatActor>(out var player))
        {
            showImpact =
                !player.IsInvulnerable &&
                player.HealthRatio > 0f;

            player.TakeDamage(
                damage,
                true,
                extraCritical
            );
        }
        else if (other.TryGetComponent<FieldDropObject>(out var dropObj))
        {
            showImpact = dropObj.HealthRatio > 0f;

            dropObj.TakeDamage(
                damage,
                extraCritical
            );
        }
        else
        {
            // 모든 일반 투사체도 벽에 충돌하면 제거
            if (IsSolidObstacle(other))
            {
                RemoveProjectile();
            }

            return;
        }

        if (weaponAttack && showImpact)
        {
            CircleCastFx.WeaponHit(
                contact,
                impactElement,
                impactLevel
            );
        }

        ApplyStatus(other);

        RemoveProjectile();
    }

    private void ApplyStatus(Collider2D other)
    {
        if (knockbackForce <= 0f && slowDuration <= 0f)
            return;

        if (!other.TryGetComponent<IStatusReceivable>(out var receiver))
            return;

        Vector2 dir =
            (rb != null && rb.linearVelocity.sqrMagnitude > 0.01f)
            ? rb.linearVelocity.normalized
            : ((Vector2)other.transform.position -
               (Vector2)transform.position).normalized;

        if (knockbackForce > 0f)
        {
            if (receiver is CombatActor player)
            {
                player.ApplyKnockback(
                    dir,
                    knockbackForce,
                    isRanged: true
                );
            }
            else
            {
                receiver.ApplyKnockback(
                    dir,
                    knockbackForce
                );
            }
        }

        if (slowDuration > 0f)
        {
            receiver.ApplySlow(
                slowMultiplier,
                slowDuration
            );
        }
    }
}
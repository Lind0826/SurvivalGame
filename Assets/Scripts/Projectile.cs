using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float damage = 25f;

    // 추가: 몬스터 화살 넉백 설정
    [Header("몬스터 화살 넉백 설정")]
    [SerializeField] private bool enableEnemyArrowKnockback = true;
    [SerializeField, Min(0f)] private float enemyArrowKnockbackForce = 5f;

    private GameObject owner;
    private bool fromBot;
    private ElementType impactElement;
    private bool weaponAttack;
    private int impactLevel;
    private float extraCritical;

    public void SetWeaponImpact(EquipmentCard weapon)
    {
        impactElement = weapon?.element ?? ElementType.None;
        impactLevel = weapon?.enhanceLevel ?? 0;
        weaponAttack = true;
        extraCritical = weapon?.equipmentType is EquipmentType.Staff or EquipmentType.Bow
            ? weapon.GetBonus().criticalDamage : 0f;
    }
    private Rigidbody2D rb;
    private bool targetsPlayerOnly;
    private Transform spinningDagger;
    private static Sprite[] fireballFrames;
    private SpriteRenderer fireballVisual;
    private Vector3 fireballOffset;
    private float fireballTime;

    public void UseCasterFireball(Vector3 hand)
    {
        fireballFrames ??= Lind.CapeHero.CapeHeroFacing.LoadThrowStrip("Fireball", false);

        if (fireballFrames == null ||
            !TryGetComponent<SpriteRenderer>(out var original))
            return;

        var child = new GameObject("FlyingFireball");
        child.transform.SetParent(transform, false);

        fireballVisual = child.AddComponent<SpriteRenderer>();
        fireballVisual.sharedMaterial = original.sharedMaterial;
        fireballVisual.sortingLayerID = original.sortingLayerID;
        fireballVisual.sortingOrder = original.sortingOrder;
        fireballVisual.sprite = fireballFrames[0];

        original.enabled = false;

        fireballOffset = transform.InverseTransformPoint(hand);
        child.transform.localPosition = fireballOffset;
    }

    // 투사체 상태 효과
    private float knockbackForce;
    private float slowMultiplier = 1f;
    private float slowDuration;

    private void Awake()
    {
        TryGetComponent(out rb);
    }

    // 기존 원거리 공격용
    public void Init(
        GameObject shooter,
        float customDamage = -1f,
        float knockback = 0f)
    {
        owner = shooter;
        fromBot = shooter != null && shooter.TryGetComponent<EnemyBotController>(out _);

        if (customDamage > 0f)
            damage = customDamage;

        knockbackForce = knockback;
    }

    // 마법진 스킬용
    public void InitMagic(
        GameObject shooter,
        float magicDamage,
        float knockback,
        float slowMul,
        float slowDur)
    {
        owner = shooter;
        fromBot = shooter != null && shooter.TryGetComponent<EnemyBotController>(out _);
        damage = magicDamage;
        knockbackForce = knockback;
        slowMultiplier = slowMul;
        slowDuration = slowDur;
    }
    public void InitEnemyMagic(GameObject shooter, float magicDamage, Vector2 velocity)
    {
        Init(shooter, magicDamage);
        targetsPlayerOnly = true;
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.linearVelocity = velocity;
        }
        Destroy(gameObject, 2f);
    }

    // 마법사 도플갱어 전용 화염구
    public void InitEnemyFireball(
        GameObject shooter,
        float fireballDamage,
        Vector2 velocity,
        Vector3 handPosition,
        float lifeTime = 2f)
    {
        // 공격력 및 발사자 설정
        Init(shooter, fireballDamage, 0f);

        // 플레이어만 공격 대상으로 지정
        targetsPlayerOnly = true;

        // 기존 화염구 애니메이션 재사용
        UseCasterFireball(handPosition);

        // 투사체 이동 설정
        if (rb != null)
        {
            rb.gravityScale = 0f;

            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            rb.linearVelocity = velocity;
        }

        // 일정 시간이 지나면 제거
        Destroy(gameObject, lifeTime);
    }
    public void InitEnemyArrow(
        GameObject shooter,
        float arrowDamage,
        Vector2 velocity,
        Sprite arrowSprite,
        int sortingOrder)
    {
        // 추가: 몬스터 화살에 넉백 강도 전달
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

        rb.gravityScale = 0f;
        rb.collisionDetectionMode =
            CollisionDetectionMode2D.Continuous;

        rb.linearVelocity = velocity;

        Destroy(gameObject, 0.9f);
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
        if (fireballVisual != null)
        {
            fireballTime += Time.deltaTime;

            fireballVisual.sprite =
                fireballFrames[(int)(fireballTime * 12f) % 8];

            fireballVisual.transform.localPosition =
                Vector3.Lerp(
                    fireballOffset,
                    Vector3.zero,
                    fireballTime / .12f
                );
        }

        if (spinningDagger != null)
        {
            spinningDagger.Rotate(
                0f, 0f, -1080f * Time.deltaTime
            );
        }

        if ((targetsPlayerOnly || spinningDagger != null) &&
            GameFlowManager.Instance != null &&
            GameFlowManager.Instance.currentState !=
            GameFlowManager.FlowState.Playing)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 발사한 본인에게는 맞지 않음
        if (fromBot && other.GetComponentInParent<EnemyBotController>() != null) return;
        if (owner != null && other.gameObject == owner)
            return;

        // 몬스터 원거리 공격
        if (targetsPlayerOnly)
        {
            if (other.TryGetComponent(out PlayerController target))
            {
                if (GameFlowManager.Instance == null ||
                    GameFlowManager.Instance.currentState ==
                    GameFlowManager.FlowState.Playing)
                {
                    target.TakeDamage(damage, isRanged: true);

                    // 추가: 몬스터 화살의 넉백 효과 적용
                    ApplyStatus(other);
                }

                gameObject.SetActive(false);
                Destroy(gameObject);
            }
            else if (!other.isTrigger &&
                     other.attachedRigidbody == null)
            {
                Destroy(gameObject);
            }

            return;
        }

        // Snapshot the contact before damage can deactivate the target.
        Vector2 contact = other.ClosestPoint(transform.position);
        bool showImpact;
        if (other.TryGetComponent<CombatActor>(out var player))
        {
            showImpact = !player.IsInvulnerable && player.HealthRatio > 0f;
            player.TakeDamage(damage, true, extraCritical);
        }
        else if (other.TryGetComponent<FieldDropObject>(out var dropObj))
        {
            showImpact = dropObj.HealthRatio > 0f;
            dropObj.TakeDamage(damage, extraCritical);
        }
        else
        {
            return;
        }

        if (weaponAttack && showImpact)
            CircleCastFx.WeaponHit(contact, impactElement, impactLevel);
        ApplyStatus(other);

        Destroy(gameObject);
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
                receiver.ApplyKnockback(dir, knockbackForce);
            }
        }

        if (slowDuration > 0f)
        {
            receiver.ApplySlow(slowMultiplier, slowDuration);
        }
    }
}

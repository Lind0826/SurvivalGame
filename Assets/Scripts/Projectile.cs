using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float damage = 25f;

    // 추가: 몬스터 화살 넉백 설정
    [Header("몬스터 화살 넉백 설정")]
    [SerializeField] private bool enableEnemyArrowKnockback = true;
    [SerializeField, Min(0f)] private float enemyArrowKnockbackForce = 5f;

    private GameObject owner;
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
        damage = magicDamage;
        knockbackForce = knockback;
        slowMultiplier = slowMul;
        slowDuration = slowDur;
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

        // 기존 플레이어 투사체 공격
        if (other.TryGetComponent<EnemyBotController>(out var bot))
        {
            bot.TakeDamage(damage);
        }
        else if (other.TryGetComponent<PlayerController>(out var player))
        {
            player.TakeDamage(damage, isRanged: true);
        }
        else if (other.TryGetComponent<FieldDropObject>(out var dropObj))
        {
            dropObj.TakeDamage(damage);
        }
        else
        {
            return;
        }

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
            if (receiver is PlayerController player)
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
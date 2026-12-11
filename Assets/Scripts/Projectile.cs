using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float damage = 25f;
    private GameObject owner;
    private Rigidbody2D rb;
    private bool targetsPlayerOnly;
    private Transform spinningDagger;

    // 마법진 스킬 효과 (일반 원거리 공격은 0 / 1 / 0)
    private float knockbackForce;
    private float slowMultiplier = 1f;
    private float slowDuration;

    private void Awake()
    {
        TryGetComponent(out rb);
    }

    // 기존 원거리 공격용 (변경 없음)
    public void Init(GameObject shooter, float customDamage = -1f)
    {
        owner = shooter;
        if (customDamage > 0f) damage = customDamage;
    }

    // 마법진 스킬용: 속성 효과를 함께 전달
    public void InitMagic(GameObject shooter, float magicDamage, float knockback, float slowMul, float slowDur)
    {
        owner = shooter;
        damage = magicDamage;
        knockbackForce = knockback;
        slowMultiplier = slowMul;
        slowDuration = slowDur;
    }

    public void InitEnemyArrow(GameObject shooter, float arrowDamage, Vector2 velocity, Sprite arrowSprite, int sortingOrder)
    {
        Init(shooter, arrowDamage);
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
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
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
            blade.sortingOrder = Mathf.Max(original.sortingOrder, 12);
            original.enabled = false;
            spinningDagger = visual.transform;
        }

        if (TryGetComponent(out CircleCollider2D hitbox))
            hitbox.radius = 0.20f;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
    }

    private void Update()
    {
        if (spinningDagger != null)
            spinningDagger.Rotate(0f, 0f, -1080f * Time.deltaTime);

        if ((targetsPlayerOnly || spinningDagger != null) && GameFlowManager.Instance != null &&
            GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 발사한 본인에게는 맞지 않음
        if (owner != null && other.gameObject == owner) return;

        if (targetsPlayerOnly)
        {
            if (other.TryGetComponent(out PlayerController target))
            {
                if (GameFlowManager.Instance == null ||
                    GameFlowManager.Instance.currentState == GameFlowManager.FlowState.Playing)
                {
                    target.TakeDamage(damage);
                }

                gameObject.SetActive(false);
                Destroy(gameObject);
            }
            else if (!other.isTrigger && other.attachedRigidbody == null)
            {
                Destroy(gameObject);
            }

            return;
        }

        if (other.TryGetComponent<EnemyBotController>(out var bot))
        {
            bot.TakeDamage(damage);
        }
        else if (other.TryGetComponent<PlayerController>(out var player))
        {
            player.TakeDamage(damage);
        }
        else if (other.TryGetComponent<FieldDropObject>(out var dropObj))
        {
            // 필드 몬스터·보물상자 (근접 공격과 같은 방식)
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
        if (knockbackForce <= 0f && slowDuration <= 0f) return;
        if (!other.TryGetComponent<IStatusReceivable>(out var receiver)) return;

        Vector2 dir = (rb != null && rb.linearVelocity.sqrMagnitude > 0.01f)
            ? rb.linearVelocity.normalized
            : ((Vector2)other.transform.position - (Vector2)transform.position).normalized;

        if (knockbackForce > 0f) receiver.ApplyKnockback(dir, knockbackForce);
        if (slowDuration > 0f) receiver.ApplySlow(slowMultiplier, slowDuration);
    }
}

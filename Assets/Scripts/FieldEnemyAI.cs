using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FieldEnemyAI : MonoBehaviour, IStatusReceivable, IResettable
{
    [Header("추적 및 전투 스탯")]
    public float moveSpeed = 2.5f;
    public float stopDistance = 1.2f;
    public float attackCooldown = 1.5f;
    public int attackDamage = 10;

    [Header("공격 시 넉백 설정")]
    [SerializeField] private bool enableKnockback = false;
    [SerializeField, Min(0f)] private float attackKnockbackForce = 5f;

    [Header("공격 전조 (플레이어가 피격 직전에 회피를 입력할 시간)")]
    public float attackWindup = 0.35f;
    [SerializeField] private bool showWindupTint = true;
    public Color telegraphColor = new Color(1f, 0.85f, 0.2f);

    [Header("상태 효과")]
    public bool statusImmune = false;

    [Header("8방향 외형 (남, 남서, 서, 북서, 북, 북동, 동, 남동)")]
    [SerializeField] private Sprite[] facingSprites;

    [Header("원거리 공격 (궁수)")]
    [SerializeField] private Projectile arrowPrefab;
    [SerializeField] private Sprite arrowSprite;
    [SerializeField, Min(0.1f)] private float arrowSpeed = 9f;
    [SerializeField, Min(0f)] private float arrowLaunchDistance = 0.42f;

    private const float KnockbackDuration = 0.2f;
    private Vector2 attackDirection = Vector2.down;

    private Transform playerTransform;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Color baseColor = Color.white;
    private float lastAttackTime;
    private Vector3 startPosition;

    private bool isWindingUp;
    private float windupTimer;
    private float followThroughTimer;
    private bool pursuing;
    private int facingIndex;
    private FieldEnemyAnimation visualAnimation;
    private bool isMage;

    private Vector2 knockbackVelocity;
    private float knockbackTimer;
    private float criticalStagger;

    public void ApplyCriticalStagger()
    {
        if (!statusImmune) criticalStagger = KnockbackDuration * CriticalHit.StaggerMultiplier;
    }
    private float slowMultiplier = 1f;
    private float slowTimer;
    private float SlowMul => slowTimer > 0f ? slowMultiplier : 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPosition = transform.position;
        sr = GetComponentInChildren<SpriteRenderer>();

        if (sr != null && TryGetComponent<FieldDropObject>(out var drop) && drop.IsBoss)
        {
            Texture2D atlas = Resources.Load<Texture2D>("EmberWyrmAtlas");
            if (atlas != null && atlas.width == 1920 && atlas.height == 1920)
            {
                gameObject.AddComponent<DragonBossCombat>().Initialize(sr, atlas);
                enabled = false;
                return;
            }
        }

        isMage = gameObject.name == SkeletonMage.EnemyName;
        if (isMage)
        {
            moveSpeed = 1.85f;
            stopDistance = 5.2f;
            attackWindup = .82f;
            attackCooldown = 2.65f;
            attackDamage = 14;
            arrowSpeed = 6.2f;
        }
        visualAnimation = FieldEnemyAnimation.Create(gameObject.name, sr);

        if (visualAnimation != null)
            sr = visualAnimation.Renderer;

        if (sr != null)
            baseColor = sr.color;

        UpdateFacing(Vector2.down);
    }

    private void OnEnable()
    {
        // 활성화될 때마다 플레이어 찾기 및 공격 타이머 초기화
        GameObject playerObj = GameObject.FindWithTag("Player");

        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }

        lastAttackTime = -attackCooldown;

        isWindingUp = false;
        followThroughTimer = 0f;
        pursuing = false;
        knockbackTimer = criticalStagger = 0f;
        slowTimer = 0f;

        SetTelegraph(false);
    }

    // 새 판 시작 시 위치와 공격 및 상태 타이머 초기화
    public void ResetState()
    {
        lastAttackTime = -attackCooldown;
        isWindingUp = false;
        windupTimer = 0f;
        followThroughTimer = 0f;
        pursuing = false;

        UpdateFacing(Vector2.down);
        SetTelegraph(false);

        knockbackTimer = criticalStagger = 0f;
        slowTimer = 0f;
        slowMultiplier = 1f;

        transform.position = startPosition;
        rb.position = startPosition;
        rb.linearVelocity = Vector2.zero;
    }

    private void OnDisable()
    {
        isWindingUp = false;
        followThroughTimer = 0f;
        pursuing = false;

        SetTelegraph(false);
    }

    private void FixedUpdate()
    {
        pursuing = false;

        // 1. 게임 플레이 중이 아니면 즉시 정지
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.currentState !=
            GameFlowManager.FlowState.Playing)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (playerTransform == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (slowTimer > 0f)
            slowTimer -= Time.fixedDeltaTime;

        // Count stun concurrently with knockback so travel distance stays unchanged.
        bool staggered = criticalStagger > 0f;
        if (staggered) criticalStagger -= Time.fixedDeltaTime;
        // 2. 넉백 중에는 추적 및 공격보다 넉백 우선
        if (knockbackTimer > 0f)
        {
            rb.linearVelocity = knockbackVelocity;
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        if (staggered)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
        // 3. 공격 전조 진행
        if (isWindingUp)
        {
            rb.linearVelocity = Vector2.zero;
            windupTimer -= Time.fixedDeltaTime;

            if (windupTimer <= 0f)
            {
                isWindingUp = false;

                followThroughTimer = visualAnimation != null
                    ? FieldEnemyAnimation.FollowThroughDuration
                    : 0f;

                SetTelegraph(false);
                HitPlayer();
            }

            return;
        }

        // 공격 후 모션 진행
        if (followThroughTimer > 0f)
        {
            followThroughTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // 4. 플레이어와의 거리 및 방향 계산
        Vector2 direction =
            playerTransform.position - transform.position;

        float distance = direction.magnitude;

        UpdateFacing(direction);

        if (distance > stopDistance)
        {
            // 사거리 밖이면 플레이어 추적
            Vector2 moveDir = direction.normalized;

            pursuing = true;

            rb.linearVelocity =
                moveDir * moveSpeed * SlowMul;
        }
        else
        {
            // 사거리 안이면 정지 후 공격 준비
            rb.linearVelocity = Vector2.zero;

            TryStartAttack(direction);
        }
    }

    private void UpdateFacing(Vector2 direction)
    {
        if (sr == null ||
            facingSprites == null ||
            facingSprites.Length != 8 ||
            direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        float clockwiseAngle =
            Mathf.Atan2(-direction.x, -direction.y) *
            Mathf.Rad2Deg;

        facingIndex =
            Mathf.RoundToInt(clockwiseAngle / 45f) & 7;

        if (visualAnimation == null &&
            facingSprites[facingIndex] != null)
        {
            sr.sprite = facingSprites[facingIndex];
        }
    }

    private void LateUpdate()
    {
        if (visualAnimation == null ||
            facingSprites == null ||
            facingSprites.Length != 8)
        {
            return;
        }

        bool playing =
            GameFlowManager.Instance == null ||
            GameFlowManager.Instance.currentState ==
            GameFlowManager.FlowState.Playing;

        int attackFrame = -1;

        if (playing && isWindingUp)
        {
            int preparationFrames =
                arrowPrefab != null ? 3 : 2;

            float progress =
                1f - windupTimer /
                Mathf.Max(0.01f, attackWindup);

            attackFrame = Mathf.Clamp(
                (int)(progress * preparationFrames),
                0,
                preparationFrames - 1
            );
        }
        else if (playing && followThroughTimer > 0f)
        {
            attackFrame =
                arrowPrefab == null &&
                followThroughTimer >
                FieldEnemyAnimation.FollowThroughDuration * 0.5f
                ? 2
                : 3;
        }

        float speed = rb.linearVelocity.magnitude;

        visualAnimation.UpdatePose(
            facingIndex,
            facingSprites[facingIndex],
            playing && pursuing && speed > 0.05f,
            speed,
            attackFrame,
            isWindingUp ? 1f - windupTimer / Mathf.Max(.01f, attackWindup) : 0f
        );
    }

    private void TryStartAttack(Vector2 direction)
    {
        if (Time.time - lastAttackTime < attackCooldown)
            return;

        lastAttackTime = Time.time;

        attackDirection =
            direction.sqrMagnitude > 0.001f
            ? direction.normalized
            : Vector2.down;

        isWindingUp = true;
        windupTimer = attackWindup;

        SetTelegraph(true);
    }

    private void HitPlayer()
    {
        if (playerTransform == null)
            return;

        // 전조 동안 플레이어가 사거리 밖으로 벗어나면 헛스윙
        float distance = Vector2.Distance(
            playerTransform.position,
            transform.position
        );

        if (distance > stopDistance * 1.3f)
            return;

        // 기존 궁수 원거리 공격
        if (arrowPrefab != null)
        {
            float angle = Mathf.Atan2(
                attackDirection.y,
                attackDirection.x
            ) * Mathf.Rad2Deg;

            Vector2 launchPosition =
                (Vector2)transform.position +
                attackDirection * arrowLaunchDistance;

            Projectile arrow = Instantiate(
                arrowPrefab,
                launchPosition,
                Quaternion.Euler(0f, 0f, angle)
            );

            if (isMage)
            {
                SkeletonMage.Launch(arrow, gameObject, attackDirection * arrowSpeed, attackDamage, sr);
                return;
            }

            arrow.InitEnemyArrow(
                gameObject,
                attackDamage,
                attackDirection * arrowSpeed,
                arrowSprite,
                sr != null ? sr.sortingOrder + 1 : 1
            );

            return;
        }

        // 근접 공격
        if (playerTransform.TryGetComponent<PlayerController>(
            out var playerController))
        {
            // 기존 대미지 적용
            playerController.TakeDamage(attackDamage);

            // 추가: 플레이어에게 넉백 적용
            if (enableKnockback && attackKnockbackForce > 0f)
            {
                Vector2 knockbackDirection =
                    (Vector2)(
                        playerTransform.position -
                        transform.position
                    );

                // 같은 위치에 있을 경우 공격 방향 사용
                if (knockbackDirection.sqrMagnitude < 0.001f)
                {
                    knockbackDirection = attackDirection;
                }

                playerController.ApplyKnockback(
                    knockbackDirection.normalized,
                    attackKnockbackForce,
                    isRanged: false
                );
            }
        }
    }

    // 몬스터가 플레이어에게 공격받아 넉백되는 기능
    public void ApplyKnockback(Vector2 direction, float force)
    {
        if (statusImmune)
            return;

        knockbackVelocity = direction.normalized * force;
        knockbackTimer = KnockbackDuration;
        followThroughTimer = 0f;

        if (isWindingUp)
        {
            isWindingUp = false;
            SetTelegraph(false);
        }
    }

    // 몬스터가 둔화 효과를 받는 기능
    public void ApplySlow(float multiplier, float duration)
    {
        if (statusImmune)
            return;

        slowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
        slowTimer = duration;
    }

    private void SetTelegraph(bool on)
    {
        if (sr != null)
        {
            sr.color = on && showWindupTint && arrowPrefab == null ? telegraphColor : baseColor;
        }
    }
}

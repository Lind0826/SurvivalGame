using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FieldEnemyAI : MonoBehaviour, IStatusReceivable, IResettable
{
    [Header("추적 및 전투 스탯")]
    public float moveSpeed = 2.5f;
    public float stopDistance = 1.2f;   // 이 거리 안으로 들어오면 멈춰서 공격
    public float attackCooldown = 1.5f; // 공격 주기(초)
    public int attackDamage = 10;

    [Header("공격 전조 (플레이어가 피격 직전에 회피를 입력할 시간)")]
    public float attackWindup = 0.35f;  // 보스는 인스펙터에서 더 길게/짧게 조정
    public Color telegraphColor = new Color(1f, 0.85f, 0.2f);

    [Header("상태 효과")]
    public bool statusImmune = false;   // 체크하면 넉백·둔화 무시 (보스용)

    private const float KnockbackDuration = 0.2f;

    private Transform playerTransform;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Color baseColor = Color.white;
    private float lastAttackTime;
    private Vector3 startPosition;

    private bool isWindingUp;
    private float windupTimer;

    private Vector2 knockbackVelocity;
    private float knockbackTimer;
    private float slowMultiplier = 1f;
    private float slowTimer;
    private float SlowMul => slowTimer > 0f ? slowMultiplier : 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPosition = transform.position;
        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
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
        knockbackTimer = 0f;
        slowTimer = 0f;
        SetTelegraph(false);
    }

    // 새 판 시작 시 GameFlowManager가 호출: 위치와 공격·상태 타이머를 처음 상태로 되돌린다
    public void ResetState()
    {
        lastAttackTime = -attackCooldown;
        isWindingUp = false;
        windupTimer = 0f;
        SetTelegraph(false);

        knockbackTimer = 0f;
        slowTimer = 0f;
        slowMultiplier = 1f;

        transform.position = startPosition;
        rb.position = startPosition;
        rb.linearVelocity = Vector2.zero;
    }

    private void OnDisable()
    {
        isWindingUp = false;
        SetTelegraph(false);
    }

    private void FixedUpdate()
    {
        // 1. 게임 플레이 중이 아니면 즉시 정지 (결과창 밀림 방지)
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
        {
            rb.linearVelocity = Vector2.zero; // 구버전 Unity는 rb.velocity = Vector2.zero;
            return;
        }

        if (playerTransform == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (slowTimer > 0f) slowTimer -= Time.fixedDeltaTime;

        // 2. 넉백 중에는 추적·공격보다 넉백이 우선
        if (knockbackTimer > 0f)
        {
            rb.linearVelocity = knockbackVelocity;
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        // 3. 공격 전조 진행 중: 멈춰서 준비하다가 끝나면 타격
        if (isWindingUp)
        {
            rb.linearVelocity = Vector2.zero;
            windupTimer -= Time.fixedDeltaTime;
            if (windupTimer <= 0f)
            {
                isWindingUp = false;
                SetTelegraph(false);
                HitPlayer();
            }
            return;
        }

        // 4. 플레이어와의 거리 및 방향 계산
        Vector2 direction = (playerTransform.position - transform.position);
        float distance = direction.magnitude;

        if (distance > stopDistance)
        {
            // 사거리 밖이면 플레이어를 향해 이동
            Vector2 moveDir = direction.normalized;
            rb.linearVelocity = moveDir * moveSpeed * SlowMul;
        }
        else
        {
            // 사거리 안에 들어오면 멈춰서 공격 준비
            rb.linearVelocity = Vector2.zero;
            TryStartAttack();
        }
    }

    private void TryStartAttack()
    {
        if (Time.time - lastAttackTime < attackCooldown) return;
        lastAttackTime = Time.time;

        isWindingUp = true;
        windupTimer = attackWindup;
        SetTelegraph(true);
    }

    private void HitPlayer()
    {
        if (playerTransform == null) return;

        // 전조 동안 플레이어가 멀리 벗어났다면 헛스윙
        float distance = Vector2.Distance(playerTransform.position, transform.position);
        if (distance > stopDistance * 1.3f) return;

        if (playerTransform.TryGetComponent<PlayerController>(out var playerController))
        {
            playerController.TakeDamage(attackDamage);
            Debug.Log($"{gameObject.name}이(가) 플레이어에게 {attackDamage} 데미지 공격!");
        }
    }

    // 불 속성: 넉백. 맞으면 진행 중이던 공격 전조도 취소된다.
    public void ApplyKnockback(Vector2 direction, float force)
    {
        if (statusImmune) return;
        knockbackVelocity = direction.normalized * force;
        knockbackTimer = KnockbackDuration;

        if (isWindingUp)
        {
            isWindingUp = false;
            SetTelegraph(false);
        }
    }

    // 물 속성: 둔화
    public void ApplySlow(float multiplier, float duration)
    {
        if (statusImmune) return;
        slowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
        slowTimer = duration;
    }

    private void SetTelegraph(bool on)
    {
        if (sr != null) sr.color = on ? telegraphColor : baseColor;
    }
}

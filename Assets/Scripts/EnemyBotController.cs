using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyBotController : MonoBehaviour, IStatusReceivable, IResettable
{
    public enum BotState { Idle, Chase, Attack }

    [Header("추적 및 공격")]
    [SerializeField] private Transform target;
    [SerializeField] private float detectRange = 8f;
    [SerializeField] private float attackRange = 1.3f;
    [SerializeField] private float moveSpeed = 4.2f;
    [SerializeField] private float attackDamage = 12f;
    [SerializeField] private float attackCooldown = 1.0f;

    [Header("공격 간격 편차 (봇마다 조금씩 다르게)")]
    [SerializeField] private float attackCooldownVariance = 0.25f;  // 공격 주기를 ±25% 범위에서 봇마다 랜덤
    [SerializeField] private float firstAttackDelayMax = 0.8f;      // 판 시작 직후 첫 공격까지 0~이 값(초) 사이로 랜덤 대기

    [Header("공격 전조 (플레이어가 피격 직전에 회피를 입력할 시간)")]
    [SerializeField] private float attackWindup = 0.35f;
    [SerializeField] private Color telegraphColor = new Color(1f, 0.85f, 0.2f);

    [Header("체력")]
    [SerializeField] private float maxHp = 80f;

    private const float KnockbackDuration = 0.2f;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Color baseColor = Color.white;
    private BotState state = BotState.Idle;
    private float currentHp;
    private float attackTimer;
    private float currentAttackCooldown;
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
        currentHp = maxHp;
        RollAttackTiming();

        if (target == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p != null) target = p.transform;
        }
    }

    // 새 판 시작 시 GameFlowManager가 호출: 체력·타이머·위치를 처음 상태로 되돌린다
    public void ResetState()
    {
        currentHp = maxHp;
        state = BotState.Idle;
        RollAttackTiming();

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

    private void Update()
    {
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
            return;
        if (currentHp <= 0f || target == null) return;

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (slowTimer > 0f) slowTimer -= Time.deltaTime;

        float dist = Vector2.Distance(transform.position, target.position);

        // 공격 전조 진행 중: 멈춰서 준비하다가 끝나면 타격
        if (isWindingUp)
        {
            state = BotState.Attack;
            windupTimer -= Time.deltaTime;
            if (windupTimer <= 0f)
            {
                isWindingUp = false;
                SetTelegraph(false);
                if (dist <= attackRange * 1.3f && target.TryGetComponent<PlayerController>(out var hitPlayer))
                {
                    hitPlayer.TakeDamage(attackDamage);
                }
                Debug.Log("AI 봇 공격!");
            }
            return;
        }

        if (dist <= attackRange)
        {
            state = BotState.Attack;
            if (attackTimer <= 0f)
            {
                attackTimer = currentAttackCooldown;
                isWindingUp = true;
                windupTimer = attackWindup;
                SetTelegraph(true);
            }
        }
        else if (dist <= detectRange)
        {
            state = BotState.Chase;
        }
        else
        {
            state = BotState.Idle;
        }
    }

    private void FixedUpdate()
    {
        if (currentHp <= 0f || target == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // 넉백 중에는 추적 이동보다 넉백이 우선
        if (knockbackTimer > 0f)
        {
            rb.linearVelocity = knockbackVelocity;
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        if (state == BotState.Chase)
        {
            Vector2 dir = ((Vector2)target.position - (Vector2)transform.position).normalized;
            rb.linearVelocity = dir * moveSpeed * SlowMul;
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    public void TakeDamage(float amount)
    {
        if (currentHp <= 0f) return;

        currentHp = Mathf.Max(0f, currentHp - amount);
        Debug.Log($"봇 피격! 남은 HP: {currentHp}");

        if (currentHp <= 0f)
        {
            Debug.Log("AI 봇 KO!");
            BattleManager.Instance?.OnCharacterKO(false); // 봇 KO -> 플레이어 승리 알림
            gameObject.SetActive(false);
        }
    }

    // 불 속성: 넉백. 맞으면 진행 중이던 공격 전조도 취소된다.
    public void ApplyKnockback(Vector2 direction, float force)
    {
        if (currentHp <= 0f) return;
        knockbackVelocity = direction.normalized * force;
        knockbackTimer = KnockbackDuration;
        CancelWindup();
    }

    // 물 속성: 둔화
    public void ApplySlow(float multiplier, float duration)
    {
        if (currentHp <= 0f) return;
        slowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
        slowTimer = duration;
    }

    // 이 봇의 공격 주기와 첫 공격 대기 시간을 랜덤으로 정한다 (판 시작마다 다시 정함)
    private void RollAttackTiming()
    {
        currentAttackCooldown = attackCooldown * Random.Range(1f - attackCooldownVariance, 1f + attackCooldownVariance);
        attackTimer = Random.Range(0f, firstAttackDelayMax);
    }

    private void CancelWindup()
    {
        if (!isWindingUp) return;
        isWindingUp = false;
        SetTelegraph(false);
    }

    private void SetTelegraph(bool on)
    {
        if (sr != null) sr.color = on ? telegraphColor : baseColor;
    }

    private void OnDisable()
    {
        isWindingUp = false;
        if (sr != null) sr.color = baseColor;
    }
}

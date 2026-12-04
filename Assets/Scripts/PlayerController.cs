
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public enum PlayerState { IdleMove, Attack, Skill, Dodge }
    [Header("이동 및 달리기 가속")]
    [SerializeField] private float walkSpeed = 5f;          // 기본 걷기 속도
    [SerializeField] private float maxSprintSpeed = 10.5f;   // 달리기 최대 속도
    [SerializeField] private float sprintAcceleration = 5f;  // 달리는 동안 초당 가속도
    [SerializeField] private float speedDeceleration = 8f;   // 달리기 해제 시 초당 감속량
    [SerializeField] private float dodgeSpeed = 11f;
    [SerializeField] private float dodgeDuration = 0.2f;
    [SerializeField] private float dodgeCooldown = 0.7f;

    [Header("스태미나")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrainRate = 28f;     // 달릴 때 초당 소모량
    [SerializeField] private float staminaRegenRate = 18f;     // 쉬프트를 뗐을 때 초당 회복량
    [SerializeField] private float staminaRegenDelay = 0.6f;    // 달리기 멈춘 뒤 회복 시작까지 대기 시간
    [SerializeField] private float minStaminaToSprint = 15f;   // 소진 후 다시 달리기 시작할 최소 스태미나

    private float currentStamina;
    private float staminaRegenTimer;
    private bool isStaminaExhausted;

    private float currentMoveSpeed;
    private bool isSprinting;

    [Header("공격 및 스킬")]
    [SerializeField] private float attackCooldown = 0.35f;
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private float attackDamage = 20f;
    [SerializeField] private LayerMask targetLayer;

    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private float projectileSpeed = 14f;
    [SerializeField] private float skillCooldown = 2.5f;

    [Header("체력")]
    [SerializeField] private float maxHp = 100f;

    private Rigidbody2D rb;
    private PlayerState state = PlayerState.IdleMove;

    private float currentHp;
    private Vector2 moveInput;
    private Vector2 lastMoveDir = Vector2.down;
    private float stateTimer;
    private float attackTimer;
    private float skillTimer;
    private float dodgeCooldownTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        currentHp = maxHp;
        currentStamina = maxStamina;
    }

    private void Update()
    {
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
        {
            currentMoveSpeed = 0f;
            isSprinting = false;
            return;
        }

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (skillTimer > 0f) skillTimer -= Time.deltaTime;
        if (dodgeCooldownTimer > 0f) dodgeCooldownTimer -= Time.deltaTime;

        if (state == PlayerState.IdleMove)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            moveInput = new Vector2(h, v).normalized;

            bool hasMoveInput = moveInput.sqrMagnitude > 0.01f;
            bool wantsSprint = hasMoveInput && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

            if (hasMoveInput)
            {
                lastMoveDir = moveInput;
                if (firePoint != null)
                {
                    firePoint.localPosition = lastMoveDir * 0.8f;
                }
            }

            // 스태미나 소진 여부 판정 (0이 되면 소진, Shift를 떼고 minStaminaToSprint 이상 차오르면 해제)
            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                isStaminaExhausted = true;
            }
            else if (isStaminaExhausted && !wantsSprint && currentStamina >= minStaminaToSprint)
            {
                isStaminaExhausted = false;
            }

            isSprinting = wantsSprint && !isStaminaExhausted && currentStamina > 0f;

            if (isSprinting)
            {
                // 달리기 중 스태미나 소모 및 속도 가속
                currentStamina = Mathf.Max(0f, currentStamina - staminaDrainRate * Time.deltaTime);
                staminaRegenTimer = staminaRegenDelay;

                if (currentMoveSpeed < walkSpeed)
                {
                    currentMoveSpeed = walkSpeed;
                }
                currentMoveSpeed = Mathf.MoveTowards(currentMoveSpeed, maxSprintSpeed, sprintAcceleration * Time.deltaTime);

                if (currentStamina <= 0f)
                {
                    isStaminaExhausted = true;
                    isSprinting = false;
                }
            }
            else
            {
                // Shift를 누르지 않을 때 자연 회복
                if (!wantsSprint)
                {
                    if (staminaRegenTimer > 0f)
                    {
                        staminaRegenTimer -= Time.deltaTime;
                    }
                    else
                    {
                        currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * Time.deltaTime);
                    }
                }

                // 걷기 상태 감속 또는 정지 감속
                if (hasMoveInput)
                {
                    currentMoveSpeed = currentMoveSpeed > walkSpeed
                        ? Mathf.MoveTowards(currentMoveSpeed, walkSpeed, speedDeceleration * Time.deltaTime)
                        : walkSpeed;
                }
                else
                {
                    currentMoveSpeed = Mathf.MoveTowards(currentMoveSpeed, 0f, speedDeceleration * Time.deltaTime);
                }
            }

            if (Input.GetKeyDown(KeyCode.Space) && dodgeCooldownTimer <= 0f)
            {
                StartDodge();
            }
            else if (Input.GetMouseButtonDown(1) && skillTimer <= 0f)
            {
                StartSkill();
            }
            else if (Input.GetMouseButtonDown(0) && attackTimer <= 0f)
            {
                StartAttack();
            }
        }
        else
        {
            currentMoveSpeed = 0f;
            isSprinting = false;
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                state = PlayerState.IdleMove;
            }
        }
    }
    private void FixedUpdate()
    {
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (state == PlayerState.IdleMove)
        {
            Vector2 velDir = moveInput.sqrMagnitude > 0.01f
                ? moveInput
                : (currentMoveSpeed > 0.01f ? lastMoveDir : Vector2.zero);

            rb.linearVelocity = velDir * currentMoveSpeed;
        }
        else if (state == PlayerState.Dodge)
        {
            Vector2 dodgeDir = moveInput.sqrMagnitude > 0.01f ? moveInput : lastMoveDir;
            rb.linearVelocity = dodgeDir.normalized * dodgeSpeed;
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void StartAttack()
    {
        state = PlayerState.Attack;
        stateTimer = 0.18f;
        attackTimer = attackCooldown;

        Vector2 hitCenter = (Vector2)transform.position + lastMoveDir * 0.9f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackRange, targetLayer);
        foreach (var hit in hits)
        {
            if (hit.TryGetComponent<PlayerController>(out var other) && other != this)
            {
                other.TakeDamage(attackDamage);
            }
            else if (hit.TryGetComponent<EnemyBotController>(out var bot))
            {
                bot.TakeDamage(attackDamage);
            }
            else if (hit.TryGetComponent<FieldDropObject>(out var dropObj))
            {
                dropObj.TakeDamage(attackDamage);
            }
        }
        Debug.Log("기본 공격 발동");
    }

    private void StartSkill()
    {
        state = PlayerState.Skill;
        stateTimer = 0.25f;
        skillTimer = skillCooldown;

        if (projectilePrefab != null && firePoint != null)
        {
            GameObject proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
            if (proj.TryGetComponent<Projectile>(out var pScript))
            {
                pScript.Init(gameObject);
            }
            if (proj.TryGetComponent<Rigidbody2D>(out var projRb))
            {
                projRb.linearVelocity = lastMoveDir * projectileSpeed;
            }
            Destroy(proj, 2f);
        }
        Debug.Log("스킬 발동");
    }

    private void StartDodge()
    {
        state = PlayerState.Dodge;
        stateTimer = dodgeDuration;
        dodgeCooldownTimer = dodgeCooldown;
        Debug.Log("회피 발동");
    }

    public void TakeDamage(float amount)
    {
        if (state == PlayerState.Dodge || currentHp <= 0f) return;
        currentHp = Mathf.Max(0f, currentHp - amount);
        Debug.Log($"피격! 남은 HP: {currentHp}");
        if (currentHp <= 0f)
        {
            BattleManager.Instance?.OnCharacterKO(true); // 플레이어 패배 알림
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector2 hitCenter = (Vector2)transform.position + lastMoveDir * 0.9f;
        Gizmos.DrawWireSphere(hitCenter, attackRange);
    }
}
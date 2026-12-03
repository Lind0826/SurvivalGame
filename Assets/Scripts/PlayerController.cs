using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public enum PlayerState { IdleMove, Attack, Skill, Dodge }

    [Header("이동 및 회피")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float dodgeSpeed = 11f;
    [SerializeField] private float dodgeDuration = 0.2f;
    [SerializeField] private float dodgeCooldown = 0.7f;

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
    }

    private void Update()
    {
        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (skillTimer > 0f) skillTimer -= Time.deltaTime;
        if (dodgeCooldownTimer > 0f) dodgeCooldownTimer -= Time.deltaTime;

        if (state == PlayerState.IdleMove)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            moveInput = new Vector2(h, v).normalized;

            if (moveInput.sqrMagnitude > 0.01f)
            {
                lastMoveDir = moveInput;
                if (firePoint != null)
                {
                    firePoint.localPosition = lastMoveDir * 0.8f;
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
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                state = PlayerState.IdleMove;
            }
        }
    }

    private void FixedUpdate()
    {
        if (state == PlayerState.IdleMove)
        {
            rb.linearVelocity = moveInput * moveSpeed;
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
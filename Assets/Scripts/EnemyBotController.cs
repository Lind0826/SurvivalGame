using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyBotController : MonoBehaviour
{
    public enum BotState { Idle, Chase, Attack }

    [Header("추적 및 공격")]
    [SerializeField] private Transform target;
    [SerializeField] private float detectRange = 8f;
    [SerializeField] private float attackRange = 1.3f;
    [SerializeField] private float moveSpeed = 4.2f;
    [SerializeField] private float attackDamage = 12f;
    [SerializeField] private float attackCooldown = 1.0f;

    [Header("체력")]
    [SerializeField] private float maxHp = 80f;

    private Rigidbody2D rb;
    private BotState state = BotState.Idle;
    private float currentHp;
    private float attackTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        currentHp = maxHp;

        if (target == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p != null) target = p.transform;
        }
    }

    private void Update()
    {
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
            return;
        if (currentHp <= 0f || target == null) return;
        if (attackTimer > 0f) attackTimer -= Time.deltaTime;

        float dist = Vector2.Distance(transform.position, target.position);

        if (dist <= attackRange)
        {
            state = BotState.Attack;
            if (attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                if (target.TryGetComponent<PlayerController>(out var player))
                {
                    player.TakeDamage(attackDamage);
                }
                Debug.Log("AI 봇 공격!");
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

        if (state == BotState.Chase)
        {
            Vector2 dir = ((Vector2)target.position - (Vector2)transform.position).normalized;
            rb.linearVelocity = dir * moveSpeed;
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
}
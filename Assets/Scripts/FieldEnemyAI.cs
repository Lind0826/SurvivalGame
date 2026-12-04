using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FieldEnemyAI : MonoBehaviour
{
    [Header("추적 및 전투 스탯")]
    public float moveSpeed = 2.5f;
    public float stopDistance = 1.2f;   // 이 거리 안으로 들어오면 멈춰서 공격
    public float attackCooldown = 1.5f; // 공격 주기(초)
    public int attackDamage = 10;

    private Transform playerTransform;
    private Rigidbody2D rb;
    private float lastAttackTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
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

        // 2. 플레이어와의 거리 및 방향 계산
        Vector2 direction = (playerTransform.position - transform.position);
        float distance = direction.magnitude;

        if (distance > stopDistance)
        {
            // 사거리 밖이면 플레이어를 향해 이동
            Vector2 moveDir = direction.normalized;
            rb.linearVelocity = moveDir * moveSpeed;
        }
        else
        {
            // 사거리 안에 들어오면 멈춰서 공격
            rb.linearVelocity = Vector2.zero;
            TryAttackPlayer();
        }
    }

    private void TryAttackPlayer()
    {
        if (Time.time - lastAttackTime < attackCooldown) return;
        lastAttackTime = Time.time;

        if (playerTransform != null && playerTransform.TryGetComponent<PlayerController>(out var playerController))
        {
            playerController.TakeDamage(attackDamage);
            Debug.Log($"{gameObject.name}이(가) 플레이어에게 {attackDamage} 데미지 공격!");
        }
    }
}
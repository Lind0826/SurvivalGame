using UnityEngine;

public class FieldDropObject : MonoBehaviour, IResettable
{
    [SerializeField] private float hp = 40f;
    [SerializeField] private ElementType dropElement = ElementType.Fire;
    [SerializeField, Min(1)] private int dropCount = 1;
    [SerializeField] private bool isBoss = false;

    private float initialHp;
    public bool IsDefeated => hp <= 0f;
    public bool IsBoss => isBoss;
    public float CurrentHealth => hp;
    internal float HealthScale { get; set; } = 1f;
    public float MaxHealth => initialHp * HealthScale;
    public float HealthRatio => Mathf.Clamp01(hp / Mathf.Max(.001f, MaxHealth));
    private PlayerResourceBars bars;
    private Vector3 startPosition;
    private Rigidbody2D rb;

    private void Awake()
    {
        initialHp = hp;
        if (isBoss || TryGetComponent<FieldEnemyAI>(out _))
        {
            if (!TryGetComponent(out bars))
                bars = gameObject.AddComponent<PlayerResourceBars>();
        }
        startPosition = transform.position;
        TryGetComponent(out rb);   // 상자처럼 Rigidbody2D가 없는 오브젝트도 있음
    }

    // 새 판 시작 시 GameFlowManager가 호출: 체력과 위치를 처음 상태로 되돌린다
    public void ResetState()
    {
        hp = MaxHealth;
        transform.position = startPosition;
        if (rb != null)
        {
            rb.position = startPosition;
            rb.linearVelocity = Vector2.zero;
        }
    }

    public void TakeDamage(float amount, float extraCritical = 0f)
    {
        if (hp <= 0f) return;
        float before = hp;
        bool critical = amount > 0f && bars != null && CriticalHit.Roll();
        if (critical) amount *= CriticalHit.DamageMultiplier + extraCritical;
        hp = Mathf.Max(0f, hp - amount);
        if (bars != null && before > hp) bars.ShowDamage(before - hp, before / MaxHealth, critical);
        if (critical && hp > 0 && TryGetComponent<FieldEnemyAI>(out var enemy))
            enemy.ApplyCriticalStagger();

        if (hp <= 0f)
        {
            var rewards = SpiritRewardManager.Instance;
            if (bars != null && GameFlowManager.Instance?.selectedMode == GameFlowManager.GameMode.Field)
                rewards?.AwardGold(isBoss ? 5000 : 500);
            if (isBoss)
            {
                for (int i = (int)SpiritRewardManager.FirstElement; i <= (int)SpiritRewardManager.LastElement; i++)
                    rewards?.AddPendingSpirits((ElementType)i, dropCount);
            }
            else
            {
                rewards?.AddPendingSpirits(dropElement, dropCount);
            }

            if (isBoss)
            {
                gameObject.SetActive(false);
                GameFlowManager.Instance?.ShowResult("필드 클리어", cleared: true);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}

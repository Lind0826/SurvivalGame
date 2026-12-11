using UnityEngine;

public class FieldDropObject : MonoBehaviour, IResettable
{
    [SerializeField] private float hp = 40f;
    [SerializeField] private ElementType dropElement = ElementType.Fire;
    [SerializeField, Min(1)] private int dropCount = 1;
    [SerializeField] private bool isBoss = false;

    private float initialHp;
    private Vector3 startPosition;
    private Rigidbody2D rb;

    private void Awake()
    {
        initialHp = hp;
        startPosition = transform.position;
        TryGetComponent(out rb);   // 상자처럼 Rigidbody2D가 없는 오브젝트도 있음
    }

    // 새 판 시작 시 GameFlowManager가 호출: 체력과 위치를 처음 상태로 되돌린다
    public void ResetState()
    {
        hp = initialHp;
        transform.position = startPosition;
        if (rb != null)
        {
            rb.position = startPosition;
            rb.linearVelocity = Vector2.zero;
        }
    }

    public void TakeDamage(float amount)
    {
        if (hp <= 0f) return;
        hp -= amount;
        Debug.Log($"{gameObject.name} 피격! 남은 HP: {hp}");

        if (hp <= 0f)
        {
            var rewards = SpiritRewardManager.Instance;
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
                Debug.Log("=== 보스 처치! 필드 클리어 및 결과창에서 정령 지급 ===");
                gameObject.SetActive(false);
                GameFlowManager.Instance?.ShowResult("필드 클리어");
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
